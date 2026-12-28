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

    public static void Heading(HBoxContainer header, int icon) => Heading(header, Icon(icon));

    public static TextureRect Heading(HBoxContainer header, Texture2D icon)
    {
        header.CustomMinimumSize = new Vector2(0, 65);
        header.Alignment = BoxContainer.AlignmentMode.Center;
        var art = new TextureRect
        {
            Texture = icon, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(68, 65), MouseFilter = Control.MouseFilterEnum.Ignore
        };
        header.AddChild(art);
        header.MoveChild(art, 0);
        header.AddThemeConstantOverride("separation", 14);
        return art;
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

    public static void Attributes(GridContainer grid, int spacing = 10)
    {
        grid.AddThemeConstantOverride("v_separation", spacing);
        // Both the profile and the collection show attribute, fighter, equipment, and result.
        int columns = grid.Columns;
        for (int i = 0; i < grid.GetChildCount(); i++)
        {
            var label = grid.GetChild<Label>(i);
            Color color = (i % columns) switch { 1 => Gold, 2 => Blue, _ => Colors.White };
            Text(label, i < columns ? Paper : color, i < columns ? 16 : 19);
        }
        grid.Draw += () =>
        {
            for (int i = 0; i < grid.GetChildCount(); i += columns)
            {
                var label = grid.GetChild<Label>(i);
                var row = new Rect2(-6, label.Position.Y-3, grid.Size.X+12, label.Size.Y+6);
                grid.DrawRect(row, i == 0 ? Ink : (i / columns) % 2 == 0 ? new Color("20385b") : new Color("192f50"));
                grid.DrawRect(new Rect2(row.Position, new Vector2(3, row.Size.Y)), i == 0 ? Gold : Orange);
            }
        };
    }

    public static void Showcase(Control host, bool highlighted) =>
        Showcase(host, highlighted ? Gold : new Color("4371ad"),
            highlighted ? new Color("bc4a0c") : new Color("204b87"));

    public static void Showcase(Control host, Color rim, Color background)
    {
        host.Draw += () =>
        {
            Vector2 center = host.Size / 2;
            float radius = Mathf.Min(center.X, center.Y) - 3;
            host.DrawCircle(center, radius, Ink);
            host.DrawCircle(center, radius-4, rim);
            host.DrawCircle(center, radius-7, Ink);
            host.DrawCircle(center, radius-10, background);
            for (int i = 0; i < 18; i++)
            {
                Vector2 ray = Vector2.Right.Rotated(Mathf.Tau*i/18);
                host.DrawColoredPolygon([center, center+ray*(radius-10),
                    center+ray.Rotated(.14f)*(radius-10)], new Color("ffffff28"));
            }
        };
    }
}
