using OrbCatcher.Core;

namespace OrbCatcher.Rendering;

/// <summary>Draws the sky, orbs, catcher and effects from the engine's current state.</summary>
public sealed class GameDrawable : IDrawable
{
    private const float FlashLength = 0.35f;

    private readonly GameEngine _engine;
    private readonly BackgroundStar[] _stars;
    private float _time;
    private float _flash;

    public GameDrawable(GameEngine engine)
    {
        _engine = engine;
        _stars = BackgroundStar.Create(70, seed: 11);
    }

    /// <summary>Moves purely visual timers (twinkling, the red flash) forward.</summary>
    public void Advance(double seconds)
    {
        var dt = (float)Math.Min(seconds, 0.1);
        _time += dt;
        _flash = Math.Max(0, _flash - dt);
    }

    /// <summary>Flashes the screen red, used when a life is lost.</summary>
    public void Flash() => _flash = FlashLength;

    public void Reset() => _flash = 0;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var width = dirtyRect.Width;
        var height = dirtyRect.Height;

        DrawSky(canvas, dirtyRect);
        BackgroundStar.DrawAll(canvas, _stars, width, height, _time);

        foreach (var orb in _engine.Orbs)
        {
            Shapes.DrawOrb(canvas, orb.Kind, orb.X, orb.Y, orb.Radius, orb.Age);
        }

        DrawPops(canvas);

        if (_engine.HasSize)
        {
            DrawCatcher(canvas);
        }

        if (_flash > 0)
        {
            canvas.FillColor = Palette.Ember.WithAlpha(0.28f * (_flash / FlashLength));
            canvas.FillRectangle(dirtyRect);
        }
    }

    private static void DrawSky(ICanvas canvas, RectF rect)
    {
        var sky = new LinearGradientPaint
        {
            StartColor = Palette.SkyTop,
            EndColor = Palette.SkyBottom,
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
        };
        canvas.SetFillPaint(sky, rect);
        canvas.FillRectangle(rect);
    }

    private void DrawCatcher(ICanvas canvas)
    {
        var c = _engine.Catcher;
        var rect = new RectF(c.Left, c.Top, c.Width, c.Height);

        var glowColor = _engine.Multiplier > 1 ? Palette.Gold : Palette.CatcherLeft;

        canvas.SaveState();
        canvas.SetShadow(SizeF.Zero, 18, glowColor.WithAlpha(0.8f));
        var paint = new LinearGradientPaint
        {
            StartColor = Palette.CatcherLeft,
            EndColor = Palette.CatcherRight,
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
        };
        canvas.SetFillPaint(paint, rect);
        canvas.FillRoundedRectangle(rect, c.Height / 2);
        canvas.RestoreState();

        // A light line along the top edge, where orbs land.
        canvas.StrokeColor = Colors.White.WithAlpha(0.7f);
        canvas.StrokeSize = 2;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.DrawLine(c.Left + c.Height / 2, c.Top + 2, c.Right - c.Height / 2, c.Top + 2);
    }

    private void DrawPops(ICanvas canvas)
    {
        foreach (var pop in _engine.Pops)
        {
            var p = pop.Progress;
            var color = pop.Caught && pop.Kind != OrbKind.Ember ? Palette.For(pop.Kind) : Palette.Ember;
            canvas.StrokeColor = color.WithAlpha(1 - p);
            canvas.StrokeSize = 3 * (1 - p) + 1;
            canvas.DrawCircle(pop.X, pop.Y, 10 + 36 * p);
        }
    }
}

/// <summary>A faint twinkling dot in the background sky.</summary>
internal readonly record struct BackgroundStar(float X, float Y, float Size, float Phase)
{
    public static BackgroundStar[] Create(int count, int seed)
    {
        var random = new Random(seed);
        var stars = new BackgroundStar[count];
        for (var i = 0; i < count; i++)
        {
            stars[i] = new BackgroundStar(
                (float)random.NextDouble(),
                (float)random.NextDouble(),
                0.6f + 1.6f * (float)random.NextDouble(),
                (float)(random.NextDouble() * Math.PI * 2));
        }

        return stars;
    }

    public static void DrawAll(ICanvas canvas, BackgroundStar[] stars, float width, float height, float time)
    {
        foreach (var star in stars)
        {
            var twinkle = 0.35f + 0.35f * MathF.Sin(time * 1.7f + star.Phase);
            canvas.FillColor = Colors.White.WithAlpha(twinkle);
            canvas.FillCircle(star.X * width, star.Y * height, star.Size);
        }
    }
}
