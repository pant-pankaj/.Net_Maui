namespace OrbCatcher.Core;

/// <summary>Tuning values for a round. The defaults are what the app ships with.</summary>
public sealed class GameConfig
{
    public int StartingLives { get; init; } = 3;

    /// <summary>How many orbs must be caught to reach the next level.</summary>
    public int CatchesPerLevel { get; init; } = 15;

    /// <summary>Seconds between spawns on level 1.</summary>
    public double BaseSpawnInterval { get; init; } = 1.1;

    /// <summary>Each level multiplies the spawn interval by this.</summary>
    public double SpawnIntervalFactor { get; init; } = 0.9;

    public double MinSpawnInterval { get; init; } = 0.35;

    /// <summary>Fall speed on level 1, as a fraction of the board height per second.</summary>
    public float BaseFallSpeed { get; init; } = 0.28f;

    /// <summary>Extra fall speed per level, as a fraction of the board height per second.</summary>
    public float FallSpeedPerLevel { get; init; } = 0.045f;

    public double BaseEmberChance { get; init; } = 0.12;
    public double EmberChancePerLevel { get; init; } = 0.03;
    public double MaxEmberChance { get; init; } = 0.35;
    public double StarChance { get; init; } = 0.06;

    public int GoldPoints { get; init; } = 1;
    public int StarPoints { get; init; } = 5;

    /// <summary>Every this many catches in a row adds 1 to the score multiplier.</summary>
    public int CombosPerMultiplier { get; init; } = 10;

    public int MaxMultiplier { get; init; } = 5;

    /// <summary>When false, nothing spawns by itself (used by tests).</summary>
    public bool AutoSpawn { get; init; } = true;

    /// <summary>Largest time step one update may take, so a hiccup never teleports orbs.</summary>
    public double MaxFrameSeconds { get; init; } = 0.05;
}
