namespace OrbCatcher.Core;

/// <summary>
/// All of Orb Catcher's rules, with no UI code. The page calls <see cref="Update"/> once a frame
/// and draws whatever state it finds here.
/// </summary>
public sealed class GameEngine
{
    private readonly GameConfig _config;
    private readonly IRandomSource _random;
    private readonly List<Orb> _orbs = new();
    private readonly List<Pop> _pops = new();
    private double _spawnTimer;
    private int _catchesThisLevel;

    public GameEngine(GameConfig? config = null, IRandomSource? random = null)
    {
        _config = config ?? new GameConfig();
        _random = random ?? new SystemRandomSource();
        Lives = _config.StartingLives;
        Level = 1;
    }

    public event EventHandler<OrbCaughtEventArgs>? OrbCaught;
    public event EventHandler<LifeLostEventArgs>? LifeLost;
    public event EventHandler<int>? LevelUp;
    public event EventHandler? GameOver;

    public GameConfig Config => _config;
    public GamePhase Phase { get; private set; } = GamePhase.Ready;
    public float Width { get; private set; }
    public float Height { get; private set; }
    public bool HasSize => Width > 0 && Height > 0;

    public int Score { get; private set; }
    public int Lives { get; private set; }
    public int Level { get; private set; }

    /// <summary>Orbs caught in a row without a mistake.</summary>
    public int Combo { get; private set; }

    public int BestCombo { get; private set; }
    public int TotalCaught { get; private set; }

    /// <summary>Score multiplier from the current streak (1 to <see cref="GameConfig.MaxMultiplier"/>).</summary>
    public int Multiplier =>
        Math.Min(_config.MaxMultiplier, 1 + Combo / Math.Max(1, _config.CombosPerMultiplier));

    public Catcher Catcher { get; } = new();
    public IReadOnlyList<Orb> Orbs => _orbs;
    public IReadOnlyList<Pop> Pops => _pops;

    public float OrbRadius => Math.Clamp(Width * 0.035f, 12f, 22f);

    public double CurrentSpawnInterval =>
        Math.Max(_config.MinSpawnInterval,
            _config.BaseSpawnInterval * Math.Pow(_config.SpawnIntervalFactor, Level - 1));

    public double CurrentEmberChance =>
        Math.Min(_config.MaxEmberChance,
            _config.BaseEmberChance + _config.EmberChancePerLevel * (Level - 1));

    /// <summary>Tells the engine how big the board is. Safe to call at any time.</summary>
    public void Resize(float width, float height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var hadSize = HasSize;
        var relativeX = hadSize ? Catcher.X / Width : 0.5f;

        Width = width;
        Height = height;

        Catcher.Width = Math.Max(64f, width * 0.24f);
        Catcher.Height = 18f;
        Catcher.Y = height - Math.Max(36f, height * 0.06f) - Catcher.Height;
        Catcher.X = relativeX * width;
        ClampCatcher();

        // Keep orbs inside the new width so none get stuck off-screen.
        foreach (var orb in _orbs)
        {
            orb.X = Math.Clamp(orb.X, orb.Radius, Math.Max(orb.Radius, width - orb.Radius));
        }
    }

    /// <summary>Starts a fresh round (also used for restart).</summary>
    public void Start()
    {
        _orbs.Clear();
        _pops.Clear();
        Score = 0;
        Lives = _config.StartingLives;
        Level = 1;
        Combo = 0;
        BestCombo = 0;
        TotalCaught = 0;
        _catchesThisLevel = 0;
        _spawnTimer = CurrentSpawnInterval * 0.5; // first orb arrives quickly
        Catcher.X = Width / 2f;
        Phase = GamePhase.Playing;
    }

    public void Pause()
    {
        if (Phase == GamePhase.Playing)
        {
            Phase = GamePhase.Paused;
        }
    }

    public void Resume()
    {
        if (Phase == GamePhase.Paused)
        {
            Phase = GamePhase.Playing;
        }
    }

    /// <summary>Moves the catcher so its centre is at <paramref name="x"/>, kept on screen.</summary>
    public void MoveCatcherTo(float x)
    {
        if (Phase != GamePhase.Playing)
        {
            return;
        }

        Catcher.X = x;
        ClampCatcher();
    }

    /// <summary>Advances the game by <paramref name="deltaSeconds"/>.</summary>
    public void Update(double deltaSeconds)
    {
        if (deltaSeconds <= 0 || !HasSize)
        {
            return;
        }

        var dt = (float)Math.Min(deltaSeconds, _config.MaxFrameSeconds);

        // Pops keep fading even after game over, so the last burst finishes nicely.
        for (var i = _pops.Count - 1; i >= 0; i--)
        {
            _pops[i].Age += dt;
            if (_pops[i].Age >= Pop.Lifetime)
            {
                _pops.RemoveAt(i);
            }
        }

        if (Phase != GamePhase.Playing)
        {
            return;
        }

        if (_config.AutoSpawn)
        {
            _spawnTimer -= dt;
            while (_spawnTimer <= 0)
            {
                SpawnRandomOrb();
                _spawnTimer += CurrentSpawnInterval;
            }
        }

        for (var i = _orbs.Count - 1; i >= 0 && Phase == GamePhase.Playing; i--)
        {
            var orb = _orbs[i];
            var previousBottom = orb.Y + orb.Radius;
            orb.Y += orb.Speed * dt;
            orb.Age += dt;

            if (HitsCatcher(orb, previousBottom))
            {
                _orbs.RemoveAt(i);
                HandleCatch(orb);
            }
            else if (orb.Y - orb.Radius > Height)
            {
                _orbs.RemoveAt(i);
                HandleMiss(orb);
            }
        }
    }

    /// <summary>Adds an orb at a chosen spot. Used by the random spawner and by tests.</summary>
    internal Orb SpawnOrb(OrbKind kind, float x, float? y = null, float? speed = null)
    {
        var radius = OrbRadius;
        var orb = new Orb(
            kind,
            Math.Clamp(x, radius, Math.Max(radius, Width - radius)),
            y ?? -radius,
            radius,
            speed ?? BaseSpeedForLevel());
        _orbs.Add(orb);
        return orb;
    }

    private void SpawnRandomOrb()
    {
        var roll = _random.NextDouble();
        var kind = roll < CurrentEmberChance
            ? OrbKind.Ember
            : roll < CurrentEmberChance + _config.StarChance
                ? OrbKind.Star
                : OrbKind.Gold;

        var radius = OrbRadius;
        var x = radius + (float)_random.NextDouble() * Math.Max(0f, Width - 2 * radius);
        var speed = BaseSpeedForLevel() * (0.85f + 0.3f * (float)_random.NextDouble());
        if (kind == OrbKind.Star)
        {
            speed *= 1.25f; // bonus orbs are a little quicker
        }

        SpawnOrb(kind, x, speed: speed);
    }

    private float BaseSpeedForLevel() =>
        Height * (_config.BaseFallSpeed + _config.FallSpeedPerLevel * (Level - 1));

    private bool HitsCatcher(Orb orb, float previousBottom)
    {
        var bottom = orb.Y + orb.Radius;

        // Only catch orbs coming down onto the top edge (or overlapping the paddle),
        // and use the previous position so a fast orb can't tunnel through.
        if (bottom < Catcher.Top || previousBottom > Catcher.Bottom)
        {
            return false;
        }

        var nearestX = Math.Clamp(orb.X, Catcher.Left, Catcher.Right);
        return Math.Abs(orb.X - nearestX) <= orb.Radius;
    }

    private void HandleCatch(Orb orb)
    {
        _pops.Add(new Pop(orb.Kind, orb.X, Catcher.Top, caught: true));

        if (orb.Kind == OrbKind.Ember)
        {
            Combo = 0;
            LoseLife(OrbKind.Ember);
            return;
        }

        // The streak built so far sets the multiplier for this catch.
        var basePoints = orb.Kind == OrbKind.Star ? _config.StarPoints : _config.GoldPoints;
        var points = basePoints * Multiplier;
        Score += points;

        Combo++;
        BestCombo = Math.Max(BestCombo, Combo);
        TotalCaught++;
        OrbCaught?.Invoke(this, new OrbCaughtEventArgs(orb.Kind, points, Combo));

        _catchesThisLevel++;
        if (_catchesThisLevel >= _config.CatchesPerLevel)
        {
            _catchesThisLevel = 0;
            Level++;
            LevelUp?.Invoke(this, Level);
        }
    }

    private void HandleMiss(Orb orb)
    {
        if (orb.Kind != OrbKind.Gold)
        {
            return; // dodging embers is good, and a missed star is just a missed bonus
        }

        _pops.Add(new Pop(orb.Kind, orb.X, Height, caught: false));
        Combo = 0;
        LoseLife(OrbKind.Gold);
    }

    private void LoseLife(OrbKind cause)
    {
        Lives = Math.Max(0, Lives - 1);
        LifeLost?.Invoke(this, new LifeLostEventArgs(cause, Lives));

        if (Lives == 0)
        {
            Phase = GamePhase.GameOver;
            _orbs.Clear();
            GameOver?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ClampCatcher()
    {
        var half = Catcher.Width / 2f;
        Catcher.X = Width <= Catcher.Width ? Width / 2f : Math.Clamp(Catcher.X, half, Width - half);
    }
}
