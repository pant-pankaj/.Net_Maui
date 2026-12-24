namespace OrbCatcher.Core;

/// <summary>The three kinds of orb that fall from the sky.</summary>
public enum OrbKind
{
    /// <summary>Worth 1 point. Letting one fall past you costs a life.</summary>
    Gold,

    /// <summary>A rare bonus worth 5 points. Missing it costs nothing.</summary>
    Star,

    /// <summary>A hazard. Catching it costs a life and breaks your streak.</summary>
    Ember,
}

/// <summary>Where the game is in its life cycle.</summary>
public enum GamePhase
{
    Ready,
    Playing,
    Paused,
    GameOver,
}

/// <summary>A falling orb. Positions are in screen units (device-independent pixels).</summary>
public sealed class Orb
{
    internal Orb(OrbKind kind, float x, float y, float radius, float speed)
    {
        Kind = kind;
        X = x;
        Y = y;
        Radius = radius;
        Speed = speed;
    }

    public OrbKind Kind { get; }
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public float Radius { get; }

    /// <summary>Fall speed in units per second.</summary>
    public float Speed { get; }

    /// <summary>Seconds since the orb appeared; the renderer uses it for a gentle pulse.</summary>
    public float Age { get; internal set; }
}

/// <summary>The player's paddle at the bottom of the screen.</summary>
public sealed class Catcher
{
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public float Width { get; internal set; }
    public float Height { get; internal set; }

    public float Left => X - Width / 2f;
    public float Right => X + Width / 2f;
    public float Top => Y;
    public float Bottom => Y + Height;
}

/// <summary>A short-lived visual burst left behind when an orb is caught or missed.</summary>
public sealed class Pop
{
    internal Pop(OrbKind kind, float x, float y, bool caught)
    {
        Kind = kind;
        X = x;
        Y = y;
        Caught = caught;
    }

    public const float Lifetime = 0.45f;

    public OrbKind Kind { get; }
    public float X { get; }
    public float Y { get; }
    public bool Caught { get; }
    public float Age { get; internal set; }

    /// <summary>0 when the pop starts, 1 when it is gone.</summary>
    public float Progress => Math.Clamp(Age / Lifetime, 0f, 1f);
}

/// <summary>Raised when the player catches an orb.</summary>
public sealed class OrbCaughtEventArgs(OrbKind kind, int points, int combo) : EventArgs
{
    public OrbKind Kind { get; } = kind;
    public int Points { get; } = points;
    public int Combo { get; } = combo;
}

/// <summary>Raised when the player loses a life.</summary>
public sealed class LifeLostEventArgs(OrbKind cause, int livesLeft) : EventArgs
{
    public OrbKind Cause { get; } = cause;
    public int LivesLeft { get; } = livesLeft;
}
