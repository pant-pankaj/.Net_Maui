using System.Diagnostics;
using OrbCatcher.Core;

namespace OrbCatcher.Rendering;

/// <summary>Slowly drifting orbs behind the start menu.</summary>
public sealed class MenuDecorDrawable : IDrawable
{
    private static readonly (OrbKind Kind, float X, float Speed, float Offset, float Size)[] Floaters =
    [
        (OrbKind.Gold, 0.12f, 0.05f, 0.10f, 14f),
        (OrbKind.Gold, 0.82f, 0.07f, 0.55f, 18f),
        (OrbKind.Star, 0.30f, 0.09f, 0.80f, 13f),
        (OrbKind.Gold, 0.62f, 0.04f, 0.30f, 11f),
        (OrbKind.Ember, 0.90f, 0.06f, 0.05f, 13f),
        (OrbKind.Gold, 0.45f, 0.06f, 0.95f, 9f),
        (OrbKind.Ember, 0.20f, 0.05f, 0.40f, 10f),
    ];

    private readonly BackgroundStar[] _stars = BackgroundStar.Create(50, seed: 5);
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var t = (float)_clock.Elapsed.TotalSeconds;
        var w = dirtyRect.Width;
        var h = dirtyRect.Height;

        BackgroundStar.DrawAll(canvas, _stars, w, h, t);

        foreach (var f in Floaters)
        {
            // Each orb falls slowly and wraps back to the top.
            var progress = (f.Offset + t * f.Speed) % 1f;
            var y = -40 + progress * (h + 80);
            var x = f.X * w + 10 * MathF.Sin(t * 0.8f + f.Offset * 6);
            Shapes.DrawOrb(canvas, f.Kind, x, y, f.Size, t + f.Offset * 10);
        }
    }
}
