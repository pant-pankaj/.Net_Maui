namespace OrbCatcher.Core;

/// <summary>Source of random numbers, so tests can make spawns predictable.</summary>
public interface IRandomSource
{
    /// <summary>Returns a number in [0, 1).</summary>
    double NextDouble();
}

public sealed class SystemRandomSource : IRandomSource
{
    private readonly Random _random;

    public SystemRandomSource(int? seed = null)
    {
        _random = seed is { } s ? new Random(s) : new Random();
    }

    public double NextDouble() => _random.NextDouble();
}
