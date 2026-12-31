using Godot;
using static HudArt;

public static class AuthUi
{
    public static HBoxContainer Title(string text)
    {
        var header = new HBoxContainer();
        ModalArt.Heading(header, Sphere);
        var title = new Label { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        ModalArt.Text(title, Paper, 32);
        header.AddChild(title);
        return header;
    }

    public static LineEdit Input(string placeholder) => new()
    {
        PlaceholderText = placeholder,
        CustomMinimumSize = new Vector2(0, 58),
    };

    public static Button PrimaryButton(string text, bool secondary = false)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 58) };
        ModalArt.ButtonStyle(button, secondary);
        button.AddThemeFontSizeOverride("font_size", 22);
        return button;
    }

    public static Button LinkButton(string text)
    {
        var button = new Button { Text = text, Flat = true };
        button.AddThemeFontOverride("font", Bold);
        button.AddThemeFontSizeOverride("font_size", 17);
        button.AddThemeColorOverride("font_color", ModalArt.Blue);
        button.AddThemeColorOverride("font_hover_color", Gold);
        button.AddThemeColorOverride("font_focus_color", Paper);
        button.AddThemeColorOverride("font_pressed_color", Orange);
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        return button;
    }

    public static Label Status() => new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        HorizontalAlignment = HorizontalAlignment.Center,
        CustomMinimumSize = new Vector2(0, 30),
    };
}
