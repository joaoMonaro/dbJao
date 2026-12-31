using Godot;

public partial class PasswordField : HBoxContainer
{
    public LineEdit Input { get; private set; } = null!;
    public string Text
    {
        get => Input.Text;
        set => Input.Text = value;
    }

    public override void _Ready()
    {
        Input = AuthUi.Input("Senha");
        Input.Secret = true;
        Input.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Button toggle = AuthUi.PrimaryButton("Mostrar", true);
        toggle.CustomMinimumSize = new Vector2(121, 58);
        toggle.AddThemeFontSizeOverride("font_size", 17);
        toggle.Pressed += () =>
        {
            Input.Secret = !Input.Secret;
            toggle.Text = Input.Secret ? "Mostrar" : "Ocultar";
            Input.GrabFocus();
        };
        AddChild(Input);
        AddChild(toggle);
    }

    public void SetEditable(bool editable) => Input.Editable = editable;
}
