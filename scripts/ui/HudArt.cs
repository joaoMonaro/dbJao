using Godot;

// Shared ink, lettering and region coordinates for the HUD and its dialogs.
internal static class HudArt
{
    public const int Face = 0, Scope = 1, Coins = 2, Punch = 3, Ki = 4, Hunt = 5, Bag = 6, Map = 7, Sphere = 8;
    public static readonly Color Ink = new("0c0d18");
    public static readonly Color Paper = new("fff3d6");
    public static readonly Color Orange = new("ff9016");
    public static readonly Color Gold = new("ffce54");
    public static readonly Color Steel = new("1c2740");
    public static readonly Color HealthLight = new("ff4146");
    public static readonly Color HealthShadow = new("92122b");
    private static readonly Texture2D Atlas = GD.Load<Texture2D>("res://assets/hud/martial.png");
    public static readonly Font Bold = GD.Load<Font>("res://scenes/ui/InterfaceBold.tres");
    public static readonly Font Display = new FontVariation
    {
        BaseFont = Bold,
        VariationTransform = new Transform2D(new Vector2(.88f, 0), new Vector2(-.18f, 1), Vector2.Zero)
    };

    public static AtlasTexture Icon(int cell) => new()
    {
        Atlas = Atlas,
        Region = new Rect2(cell % 3 * 418, cell / 3 * 418, 418, 418),
        FilterClip = true
    };

    public static void Stamp(CanvasItem host, int cell, Rect2 dest, Color? tint = null)
    {
        host.DrawTextureRectRegion(Atlas, dest,
            new Rect2(cell % 3 * 418, cell / 3 * 418, 418, 418), tint ?? Colors.White);
    }

    public static void Caption(CanvasItem host, string text, float x, float baseline, int size,
        Color color, float width = -1, HorizontalAlignment align = HorizontalAlignment.Left, int stroke = 5)
    {
        var at = new Vector2(x, baseline);
        if (stroke > 0)
            host.DrawStringOutline(Display, at, text, align, width, size, stroke, Ink);
        host.DrawString(Display, at, text, align, width, size, color);
    }

    // Horizontal slash with parallel, slanted ends. Outer and inner bevels share this geometry.
    public static void Slash(CanvasItem host, float x, float y, float w, float h, float skew, Color color)
    {
        host.DrawColoredPolygon([new(x+skew,y),new(x+w,y),new(x+w-skew,y+h),new(x,y+h)],color);
    }

    // The bevel is part of the frame; only the straight section scales with the value.
    public static void FillGauge(ProgressBar bar, Rect2 track, float bevel, Color light, Color dark)
    {
        float x = track.Position.X, y = track.Position.Y, h = track.Size.Y;
        Slash(bar, x, y, track.Size.X, h, bevel, Steel);
        if (bar.Ratio <= 0)
            return;

        // A living boss may have less than one pixel of HP remaining.
        float fill = Mathf.Max(2, (track.Size.X - bevel) * (float)bar.Ratio);

        Slash(bar, x, y, fill + bevel, h, bevel, dark);
        Slash(bar, x + bevel * .42f, y, fill + bevel * .58f, h * .58f, bevel * .58f, light);
        Slash(bar, x + bevel * .82f, y, fill + bevel * .18f, h * .18f, bevel * .18f, light.Lightened(.42f));
        if (fill > 19)
            Slash(bar, x + fill - 13, y, 12 + bevel, h, bevel, new Color(1, 1, 1, .18f));
    }

    public static void Badge(CanvasItem host, Rect2 rect, string text, int fontSize, bool lit = false)
    {
        float w = rect.Size.X, h = rect.Size.Y;
        float x = rect.Position.X, y = rect.Position.Y;
        Slash(host, x, y, w, h, 10, Ink);
        Slash(host, x+4, y+3, w-8, h-6, 8, lit ? Gold : Paper);
        Slash(host, x+4, y+h-7, w-11, 4, 2, lit ? Orange : new Color("dfab70"));
        Caption(host, text, x, y+h*.5f+fontSize*.36f-1, fontSize, Ink, w, HorizontalAlignment.Center, 0);
    }
}
