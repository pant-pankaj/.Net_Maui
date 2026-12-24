using OrbCatcher.Core;

namespace OrbCatcher.Services;

/// <summary>Stores values with MAUI Preferences, which survive app restarts.</summary>
public sealed class PreferencesKeyValueStore : IKeyValueStore
{
    public int GetInt(string key, int defaultValue) => Preferences.Default.Get(key, defaultValue);

    public void SetInt(string key, int value) => Preferences.Default.Set(key, value);
}

/// <summary>The few shared services the pages need.</summary>
public static class GameServices
{
    private static HighScoreStore? _highScores;

    /// <summary>Best score and rounds played, saved on the device.</summary>
    public static HighScoreStore HighScores
    {
        get => _highScores ??= new HighScoreStore(new PreferencesKeyValueStore());
        set => _highScores = value;
    }

    /// <summary>Short vibration, ignored on devices that can't do it.</summary>
    public static void Buzz(bool strong = false)
    {
        try
        {
            if (HapticFeedback.Default.IsSupported)
            {
                HapticFeedback.Default.Perform(strong ? HapticFeedbackType.LongPress : HapticFeedbackType.Click);
            }
        }
        catch (Exception)
        {
            // Haptics are a nice extra; never let them crash a round.
        }
    }
}
