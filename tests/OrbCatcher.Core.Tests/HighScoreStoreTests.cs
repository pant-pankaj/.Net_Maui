using OrbCatcher.Core;

namespace OrbCatcher.Core.Tests;

public class HighScoreStoreTests
{
    [Fact]
    public void Starts_at_zero()
    {
        var scores = new HighScoreStore(new InMemoryKeyValueStore());

        Assert.Equal(0, scores.Best);
        Assert.Equal(0, scores.GamesPlayed);
    }

    [Fact]
    public void Keeps_only_the_best_score()
    {
        var scores = new HighScoreStore(new InMemoryKeyValueStore());

        Assert.True(scores.Submit(40));
        Assert.False(scores.Submit(25));
        Assert.False(scores.Submit(40));
        Assert.True(scores.Submit(41));

        Assert.Equal(41, scores.Best);
        Assert.Equal(4, scores.GamesPlayed);
    }

    [Fact]
    public void Survives_a_new_store_instance_over_the_same_storage()
    {
        var storage = new InMemoryKeyValueStore();
        new HighScoreStore(storage).Submit(77);

        var reopened = new HighScoreStore(storage);

        Assert.Equal(77, reopened.Best);
        Assert.Equal(1, reopened.GamesPlayed);
    }

    [Fact]
    public void Zero_is_not_a_new_best()
    {
        var scores = new HighScoreStore(new InMemoryKeyValueStore());

        Assert.False(scores.Submit(0));
        Assert.Equal(1, scores.GamesPlayed);
    }

    [Fact]
    public void Rejects_negative_scores()
    {
        var scores = new HighScoreStore(new InMemoryKeyValueStore());

        Assert.Throws<ArgumentOutOfRangeException>(() => scores.Submit(-1));
    }

    [Fact]
    public void Reset_clears_everything()
    {
        var scores = new HighScoreStore(new InMemoryKeyValueStore());
        scores.Submit(12);

        scores.Reset();

        Assert.Equal(0, scores.Best);
        Assert.Equal(0, scores.GamesPlayed);
    }
}
