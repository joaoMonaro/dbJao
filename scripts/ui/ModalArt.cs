using Godot;
using static HudArt;

internal static class ModalArt
{
    public static readonly Color Blue = new("74e5ff");
    private static readonly Color Navy = new("12223e");

    public static StyleBoxFlat Box(Color fill, Color edge, int padding = 0, int border = 3)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
        box.SetBorderWidthAll(border);
        box.SetContentMarginAll(padding);
        box.SetCornerRadiusAll(5);
        return box;
    }

    public static void Frame(PanelContainer panel, int padding = 0)
    {
        var frame = Box(Ink, Ink, padding, 5);
        frame.ShadowColor = new Color("00000086");
        frame.ShadowSize = 15;
        frame.ShadowOffset = new Vector2(0, 9);
        panel.AddThemeStyleboxOverride("panel", frame);
        panel.Draw += () =>
        {
            float w = panel.Size.X, h = panel.Size.Y;
            panel.DrawRect(new Rect2(4, 4, w-8, h-8), Orange, false, 4);
            panel.DrawRect(new Rect2(8, 8, w-16, h-16), Paper, false, 2);
            panel.DrawRect(new Rect2(12, 12, w-24, h-24), Navy);
            panel.DrawRect(new Rect2(12, 12, w-24, 86), Ink);
            Slash(panel, 10, 10, w*.54f, 5, 19, Gold);
            Slash(panel, 12, 93, w-24, 5, 9, Orange);
            Slash(panel, 12, 93, w*.32f, 5, 12, Gold);
            for (int i = 0; i < 6; i++)
                Slash(panel, w-232+i*21, 14, 80, 77, 61, new Color("273149"));
            Slash(panel, -9, h-14, w*.35f, 9, 23, Orange);
            Slash(panel, w*.65f, h-14, w*.36f, 9, 23, Gold);
        };
    }

    public static void Heading(HBoxContainer header, int icon)
    {
        header.CustomMinimumSize = new Vector2(0, 65);
        header.Alignment = BoxContainer.AlignmentMode.Center;
        var art = new TextureRect
        {
            Texture = Icon(icon), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(68, 65), MouseFilter = Control.MouseFilterEnum.Ignore
        };
        header.AddChild(art);
        header.MoveChild(art, 0);
        header.AddThemeConstantOverride("separation", 14);
    }

    public static void Text(Label label, Color color, int size)
    {
        label.AddThemeFontOverride("font", size >= 24 ? Display : Bold);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
    }

    public static void ButtonStyle(Button button, bool secondary = false)
    {
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var normal = Box(secondary ? new Color("244c88") : Gold, Ink, 10, 4);
        normal.Skew = new Vector2(-.13f, 0);
        button.AddThemeFontOverride("font", Bold);
        button.AddThemeColorOverride("font_focus_color", secondary ? Paper : Ink);
        button.AddThemeStyleboxOverride("focus", Box(Colors.Transparent, Paper, 0, 2));
        button.AddThemeFontSizeOverride("font_size", 19);
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeColorOverride("font_color", secondary ? Paper : Ink);
        foreach (string state in new[] { "hover", "pressed", "disabled" })
        {
            var box = (StyleBoxFlat)normal.Duplicate();
            box.BgColor = state switch
            {
                "hover" => Paper,
                "pressed" => Orange,
                _ => new Color("233450")
            };
            box.BorderColor = state == "hover" ? Orange : Ink;
            button.AddThemeStyleboxOverride(state, box);
            button.AddThemeColorOverride($"font_{state}_color", state == "disabled" ? new Color("b5c6dd") : Ink);
        }
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
    }

    public static void Showcase(Control host, bool equipped)
    {
        host.Draw += () =>
        {
            Vector2 center = host.Size / 2;
            float radius = Mathf.Min(center.X, center.Y) - 3;
            host.DrawCircle(center, radius, Ink);
            host.DrawCircle(center, radius-4, equipped ? Gold : new Color("4371ad"));
            host.DrawCircle(center, radius-7, Ink);
            host.DrawCircle(center, radius-10, equipped ? new Color("bc4a0c") : new Color("204b87"));
            for (int i = 0; i < 18; i++)
            {
                Vector2 ray = Vector2.Right.Rotated(Mathf.Tau*i/18);
                host.DrawColoredPolygon([center, center+ray*(radius-10),
                    center+ray.Rotated(.14f)*(radius-10)], new Color("ffffff28"));
            }
        };
    }
}
