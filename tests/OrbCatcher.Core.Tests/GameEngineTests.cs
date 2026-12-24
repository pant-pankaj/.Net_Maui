using OrbCatcher.Core;

namespace OrbCatcher.Core.Tests;

public class GameEngineTests
{
    private const float BoardWidth = 400f;
    private const float BoardHeight = 800f;

    private static GameEngine NewGame(GameConfig? config = null, IRandomSource? random = null)
    {
        var engine = new GameEngine(config ?? new GameConfig { AutoSpawn = false }, random);
        engine.Resize(BoardWidth, BoardHeight);
        engine.Start();
        return engine;
    }

    private static void RunFor(GameEngine engine, double seconds, double step = 1.0 / 60)
    {
        for (var t = 0.0; t < seconds; t += step)
        {
            engine.Update(step);
        }
    }

    /// <summary>Drops an orb straight onto the middle of the catcher and lets it land.</summary>
    private static void CatchOne(GameEngine engine, OrbKind kind)
    {
        engine.SpawnOrb(kind, engine.Catcher.X, y: engine.Catcher.Top - 40, speed: 800);
        RunFor(engine, 0.2);
    }

    /// <summary>Drops an orb far from the catcher and lets it fall off the bottom.</summary>
    private static void MissOne(GameEngine engine, OrbKind kind)
    {
        engine.MoveCatcherTo(BoardWidth); // park the catcher on the right
        engine.SpawnOrb(kind, 0, y: BoardHeight - 20, speed: 800);
        RunFor(engine, 0.2);
    }

    [Fact]
    public void New_round_starts_with_full_lives_and_zero_score()
    {
        var engine = NewGame();

        Assert.Equal(GamePhase.Playing, engine.Phase);
        Assert.Equal(3, engine.Lives);
        Assert.Equal(0, engine.Score);
        Assert.Equal(1, engine.Level);
        Assert.Empty(engine.Orbs);
        Assert.Equal(BoardWidth / 2, engine.Catcher.X);
    }

    [Fact]
    public void Engine_waits_in_ready_phase_until_started()
    {
        var engine = new GameEngine(new GameConfig { AutoSpawn = false });
        engine.Resize(BoardWidth, BoardHeight);

        Assert.Equal(GamePhase.Ready, engine.Phase);
        engine.Update(0.5);
        Assert.Equal(GamePhase.Ready, engine.Phase);
    }

    [Fact]
    public void Catching_a_gold_orb_scores_one_point_and_builds_the_streak()
    {
        var engine = NewGame();
        OrbCaughtEventArgs? caught = null;
        engine.OrbCaught += (_, e) => caught = e;

        CatchOne(engine, OrbKind.Gold);

        Assert.Equal(1, engine.Score);
        Assert.Equal(1, engine.Combo);
        Assert.Equal(3, engine.Lives);
        Assert.Empty(engine.Orbs);
        Assert.NotNull(caught);
        Assert.Equal(OrbKind.Gold, caught!.Kind);
        Assert.Equal(1, caught.Points);
    }

    [Fact]
    public void Catching_a_star_scores_five_points()
    {
        var engine = NewGame();

        CatchOne(engine, OrbKind.Star);

        Assert.Equal(5, engine.Score);
    }

    [Fact]
    public void Catching_an_ember_costs_a_life_and_breaks_the_streak()
    {
        var engine = NewGame();
        CatchOne(engine, OrbKind.Gold);
        CatchOne(engine, OrbKind.Gold);
        LifeLostEventArgs? lost = null;
        engine.LifeLost += (_, e) => lost = e;

        CatchOne(engine, OrbKind.Ember);

        Assert.Equal(2, engine.Lives);
        Assert.Equal(0, engine.Combo);
        Assert.Equal(2, engine.Score);
        Assert.Equal(2, engine.BestCombo);
        Assert.Equal(OrbKind.Ember, lost!.Cause);
        Assert.Equal(2, lost.LivesLeft);
    }

    [Fact]
    public void Missing_a_gold_orb_costs_a_life()
    {
        var engine = NewGame();

        MissOne(engine, OrbKind.Gold);

        Assert.Equal(2, engine.Lives);
        Assert.Empty(engine.Orbs);
    }

    [Theory]
    [InlineData(OrbKind.Ember)]
    [InlineData(OrbKind.Star)]
    public void Letting_embers_and_stars_fall_costs_nothing(OrbKind kind)
    {
        var engine = NewGame();

        MissOne(engine, kind);

        Assert.Equal(3, engine.Lives);
        Assert.Empty(engine.Orbs);
    }

    [Fact]
    public void Losing_the_last_life_ends_the_round()
    {
        var engine = NewGame();
        var gameOverRaised = 0;
        engine.GameOver += (_, _) => gameOverRaised++;
        engine.SpawnOrb(OrbKind.Gold, 0, y: 100, speed: 10); // still falling when the round ends

        CatchOne(engine, OrbKind.Ember);
        CatchOne(engine, OrbKind.Ember);
        CatchOne(engine, OrbKind.Ember);

        Assert.Equal(GamePhase.GameOver, engine.Phase);
        Assert.Equal(0, engine.Lives);
        Assert.Equal(1, gameOverRaised);
        Assert.Empty(engine.Orbs);

        // Nothing more happens once it's over.
        engine.SpawnOrb(OrbKind.Gold, engine.Catcher.X, y: engine.Catcher.Top - 40, speed: 800);
        RunFor(engine, 0.2);
        Assert.Equal(0, engine.Score);
        Assert.Equal(1, gameOverRaised);
    }

    [Fact]
    public void A_long_streak_raises_the_multiplier()
    {
        var engine = NewGame(new GameConfig { AutoSpawn = false, CatchesPerLevel = 1000 });

        for (var i = 0; i < 10; i++)
        {
            CatchOne(engine, OrbKind.Gold);
        }

        Assert.Equal(10, engine.Score);
        Assert.Equal(2, engine.Multiplier);

        CatchOne(engine, OrbKind.Gold);
        Assert.Equal(12, engine.Score);
    }

    [Fact]
    public void Multiplier_is_capped()
    {
        var engine = NewGame(new GameConfig { AutoSpawn = false, CatchesPerLevel = 1000 });

        for (var i = 0; i < 80; i++)
        {
            CatchOne(engine, OrbKind.Gold);
        }

        Assert.Equal(engine.Config.MaxMultiplier, engine.Multiplier);
    }

    [Fact]
    public void Catching_enough_orbs_levels_up_and_makes_it_harder()
    {
        var engine = NewGame();
        var intervalBefore = engine.CurrentSpawnInterval;
        var emberChanceBefore = engine.CurrentEmberChance;
        int? newLevel = null;
        engine.LevelUp += (_, level) => newLevel = level;

        for (var i = 0; i < engine.Config.CatchesPerLevel; i++)
        {
            CatchOne(engine, OrbKind.Gold);
        }

        Assert.Equal(2, engine.Level);
        Assert.Equal(2, newLevel);
        Assert.True(engine.CurrentSpawnInterval < intervalBefore);
        Assert.True(engine.CurrentEmberChance > emberChanceBefore);
    }

    [Fact]
    public void Spawn_interval_and_ember_chance_never_pass_their_limits()
    {
        var engine = NewGame(new GameConfig { AutoSpawn = false, CatchesPerLevel = 1 });

        for (var i = 0; i < 60; i++)
        {
            CatchOne(engine, OrbKind.Gold);
        }

        Assert.Equal(61, engine.Level);
        Assert.Equal(engine.Config.MinSpawnInterval, engine.CurrentSpawnInterval);
        Assert.Equal(engine.Config.MaxEmberChance, engine.CurrentEmberChance);
    }

    [Fact]
    public void Catcher_stays_on_screen()
    {
        var engine = NewGame();
        var half = engine.Catcher.Width / 2;

        engine.MoveCatcherTo(-500);
        Assert.Equal(half, engine.Catcher.X);

        engine.MoveCatcherTo(5000);
        Assert.Equal(BoardWidth - half, engine.Catcher.X);
    }

    [Fact]
    public void Pausing_freezes_orbs_and_the_catcher()
    {
        var engine = NewGame();
        var orb = engine.SpawnOrb(OrbKind.Gold, 50, y: 100, speed: 200);
        var catcherX = engine.Catcher.X;

        engine.Pause();
        RunFor(engine, 1);
        engine.MoveCatcherTo(10);

        Assert.Equal(GamePhase.Paused, engine.Phase);
        Assert.Equal(100, orb.Y);
        Assert.Equal(catcherX, engine.Catcher.X);

        engine.Resume();
        engine.Update(0.01);
        Assert.Equal(GamePhase.Playing, engine.Phase);
        Assert.True(orb.Y > 100);
    }

    [Fact]
    public void Restarting_resets_everything()
    {
        var engine = NewGame();
        CatchOne(engine, OrbKind.Star);
        CatchOne(engine, OrbKind.Ember);
        engine.SpawnOrb(OrbKind.Gold, 100, y: 10);

        engine.Start();

        Assert.Equal(0, engine.Score);
        Assert.Equal(3, engine.Lives);
        Assert.Equal(0, engine.Combo);
        Assert.Equal(0, engine.BestCombo);
        Assert.Equal(1, engine.Level);
        Assert.Empty(engine.Orbs);
        Assert.Empty(engine.Pops);
    }

    [Fact]
    public void A_very_fast_orb_cannot_pass_through_the_catcher()
    {
        var engine = NewGame();
        engine.SpawnOrb(OrbKind.Gold, engine.Catcher.X, y: engine.Catcher.Top - 120, speed: 8000);

        engine.Update(0.05);

        Assert.Equal(1, engine.Score);
    }

    [Fact]
    public void Big_frame_gaps_are_capped()
    {
        var engine = NewGame();
        var orb = engine.SpawnOrb(OrbKind.Gold, 20, y: 0, speed: 100);

        engine.Update(10); // e.g. the app was suspended

        Assert.Equal(100 * (float)engine.Config.MaxFrameSeconds, orb.Y, 3);
    }

    [Fact]
    public void Spawner_drops_orbs_by_itself()
    {
        // 0.5 is above the ember and star chances, so every orb is gold.
        var engine = NewGame(new GameConfig(), new FixedRandom(0.5));

        RunFor(engine, 0.6);

        var orb = Assert.Single(engine.Orbs);
        Assert.Equal(OrbKind.Gold, orb.Kind);
        Assert.InRange(orb.X, orb.Radius, BoardWidth - orb.Radius);
    }

    [Theory]
    [InlineData(0.0, OrbKind.Ember)]
    [InlineData(0.13, OrbKind.Star)]
    [InlineData(0.9, OrbKind.Gold)]
    public void Spawner_picks_the_kind_from_the_roll(double roll, OrbKind expected)
    {
        var engine = NewGame(new GameConfig(), new FixedRandom(roll));

        RunFor(engine, 0.6);

        Assert.Equal(expected, engine.Orbs[0].Kind);
    }

    [Fact]
    public void Resizing_keeps_the_catcher_in_the_same_relative_place()
    {
        var engine = NewGame();
        engine.MoveCatcherTo(100); // a quarter of the way across

        engine.Resize(800, 600);

        Assert.Equal(200, engine.Catcher.X, 3);
        Assert.True(engine.Catcher.Bottom < 600);
    }

    [Fact]
    public void Updates_are_ignored_until_the_board_has_a_size()
    {
        var engine = new GameEngine(new GameConfig(), new FixedRandom(0.5));
        engine.Start();

        engine.Update(1);

        Assert.Empty(engine.Orbs);
    }

    [Fact]
    public void Pops_fade_out()
    {
        var engine = NewGame();
        CatchOne(engine, OrbKind.Gold);
        Assert.NotEmpty(engine.Pops);

        RunFor(engine, Pop.Lifetime + 0.1);

        Assert.Empty(engine.Pops);
    }

    private sealed class FixedRandom(double value) : IRandomSource
    {
        public double NextDouble() => value;
    }
}
