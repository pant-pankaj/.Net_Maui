using OrbCatcher.Core;

namespace OrbCatcher.Rendering;

/// <summary>Colours shared by everything drawn on the board.</summary>
internal static class Palette
{
    public static readonly Color SkyTop = Color.FromArgb("#0B1026");
    public static readonly Color SkyBottom = Color.FromArgb("#1B2350");
    public static readonly Color Gold = Color.FromArgb("#FFC83D");
    public static readonly Color GoldLight = Color.FromArgb("#FFF1B8");
    public static readonly Color Frost = Color.FromArgb("#7DF9FF");
    public static readonly Color Ember = Color.FromArgb("#FF4D5E");
    public static readonly Color EmberCore = Color.FromArgb("#FFB199");
    public static readonly Color CatcherLeft = Color.FromArgb("#2EE6C5");
    public static readonly Color CatcherRight = Color.FromArgb("#6C4CF5");

    public static Color For(OrbKind kind) => kind switch
    {
        OrbKind.Gold => Gold,
        OrbKind.Star => Frost,
        _ => Ember,
    };
}

/// <summary>Small drawing helpers for the three orb shapes.</summary>
internal static class Shapes
{
    public static void DrawGold(ICanvas canvas, float x, float y, float r, float pulse)
    {
        canvas.SaveState();
        canvas.SetShadow(SizeF.Zero, 16 + 6 * pulse, Palette.Gold.WithAlpha(0.9f));
        canvas.FillColor = Palette.Gold;
        canvas.FillCircle(x, y, r);
        canvas.RestoreState();

        canvas.FillColor = Palette.GoldLight.WithAlpha(0.85f);
        canvas.FillCircle(x - r * 0.3f, y - r * 0.3f, r * 0.35f);
    }

    public static void DrawStar(ICanvas canvas, float x, float y, float r, float spin)
    {
        var path = new PathF();
        const int points = 5;
        for (var i = 0; i < points * 2; i++)
        {
            var radius = i % 2 == 0 ? r * 1.15f : r * 0.5f;
            var angle = spin + i * MathF.PI / points - MathF.PI / 2;
            var px = x + radius * MathF.Cos(angle);
            var py = y + radius * MathF.Sin(angle);
            if (i == 0)
            {
                path.MoveTo(px, py);
            }
            else
            {
                path.LineTo(px, py);
            }
        }

        path.Close();

        canvas.SaveState();
        canvas.SetShadow(SizeF.Zero, 20, Palette.Frost);
        canvas.FillColor = Palette.Frost;
        canvas.FillPath(path);
        canvas.RestoreState();

        canvas.FillColor = Colors.White.WithAlpha(0.9f);
        canvas.FillCircle(x, y, r * 0.22f);
    }

    public static void DrawEmber(ICanvas canvas, float x, float y, float r, float spin)
    {
        var path = new PathF();
        const int spikes = 8;
        for (var i = 0; i < spikes * 2; i++)
        {
            var radius = i % 2 == 0 ? r * 1.2f : r * 0.78f;
            var angle = spin + i * MathF.PI / spikes;
            var px = x + radius * MathF.Cos(angle);
            var py = y + radius * MathF.Sin(angle);
            if (i == 0)
            {
                path.MoveTo(px, py);
            }
            else
            {
                path.LineTo(px, py);
            }
        }

        path.Close();

        canvas.SaveState();
        canvas.SetShadow(SizeF.Zero, 14, Palette.Ember);
        canvas.FillColor = Palette.Ember;
        canvas.FillPath(path);
        canvas.RestoreState();

        canvas.FillColor = Palette.EmberCore;
        canvas.FillCircle(x, y, r * 0.42f);
    }

    public static void DrawOrb(ICanvas canvas, OrbKind kind, float x, float y, float r, float age)
    {
        switch (kind)
        {
            case OrbKind.Gold:
                DrawGold(canvas, x, y, r, 0.5f + 0.5f * MathF.Sin(age * 6f));
                break;
            case OrbKind.Star:
                DrawStar(canvas, x, y, r, age * 2.5f);
                break;
            default:
                DrawEmber(canvas, x, y, r, age * 1.5f);
                break;
        }
    }
}
