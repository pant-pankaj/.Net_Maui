namespace OrbCatcher.Core;

/// <summary>Minimal key/value storage. The app backs it with MAUI Preferences.</summary>
public interface IKeyValueStore
{
    int GetInt(string key, int defaultValue);
    void SetInt(string key, int value);
}

/// <summary>An in-memory store, handy for tests and previews.</summary>
public sealed class InMemoryKeyValueStore : IKeyValueStore
{
    private readonly Dictionary<string, int> _values = new();

    public int GetInt(string key, int defaultValue) =>
        _values.TryGetValue(key, out var value) ? value : defaultValue;

    public void SetInt(string key, int value) => _values[key] = value;
}

/// <summary>Keeps the best score and the number of rounds played on the device.</summary>
public sealed class HighScoreStore
{
    internal const string BestKey = "orbcatcher.best";
    internal const string PlayedKey = "orbcatcher.played";

    private readonly IKeyValueStore _store;

    public HighScoreStore(IKeyValueStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public int Best => Math.Max(0, _store.GetInt(BestKey, 0));

    public int GamesPlayed => Math.Max(0, _store.GetInt(PlayedKey, 0));

    /// <summary>Records a finished round. Returns true when it set a new best.</summary>
    public bool Submit(int score)
    {
        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "A score can't be negative.");
        }

        _store.SetInt(PlayedKey, GamesPlayed + 1);

        if (score <= Best)
        {
            return false;
        }

        _store.SetInt(BestKey, score);
        return true;
    }

    public void Reset()
    {
        _store.SetInt(BestKey, 0);
        _store.SetInt(PlayedKey, 0);
    }
}
