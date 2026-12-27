using Godot;
using System;

public partial class LoginScreen : VBoxContainer
{
    public event Action<string, string>? LoginRequested;
    public event Action? RegisterRequested;
    public event Action? ForgotPasswordRequested;

    private LineEdit _email = null!;
    private PasswordField _password = null!;
    private Button _submit = null!;
    private Label _status = null!;

    public override void _Ready()
    {
        Label logo = new() { Text = "DBJAO", ThemeTypeVariation = "GameLogo" };
        AddChild(logo);
        AddChild(new Label { Text = "Entrar no jogo", ThemeTypeVariation = "LoginTitle" });

        VBoxContainer emailGroup = new();
        emailGroup.AddThemeConstantOverride("separation", 6);
        AddChild(emailGroup);
        emailGroup.AddChild(new Label { Text = "E-mail" });
        _email = AuthUi.Input("voce@exemplo.com");
        emailGroup.AddChild(_email);

        VBoxContainer passwordGroup = new();
        passwordGroup.AddThemeConstantOverride("separation", 6);
        AddChild(passwordGroup);
        HBoxContainer row = new();
        passwordGroup.AddChild(row);
        row.AddChild(new Label { Text = "Senha", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        Button forgot = AuthUi.LinkButton("Esqueci minha senha");
        forgot.Pressed += () => ForgotPasswordRequested?.Invoke();
        row.AddChild(forgot);
        _password = new PasswordField { CustomMinimumSize = new Vector2(0, 46) };
        passwordGroup.AddChild(_password);
        _password.Input.PlaceholderText = "Digite sua senha";

        _submit = AuthUi.PrimaryButton("Entrar");
        _submit.ThemeTypeVariation = "LoginButton";
        _submit.Pressed += Submit;
        AddChild(_submit);
        _status = AuthUi.Status();
        AddChild(_status);

        HBoxContainer signup = new() { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(signup);
        signup.AddChild(new Label { Text = "Ainda não tem conta?" });
        Button register = AuthUi.LinkButton("Criar conta");
        register.Pressed += () => RegisterRequested?.Invoke();
        signup.AddChild(register);
        AddChild(new Label
        {
            Text = $"v{ClientConfiguration.Version}",
            HorizontalAlignment = HorizontalAlignment.Center,
            ThemeTypeVariation = "VersionLabel",
            Modulate = new Color(0.72f, 0.75f, 0.82f),
        });
        _email.TextSubmitted += _ => _password.Input.GrabFocus();
        _password.Input.TextSubmitted += _ => Submit();
    }

    public void Activate(string email = "", string message = "")
    {
        if (!string.IsNullOrWhiteSpace(email))
            _email.Text = email;
        SetStatus(message, false);
        _email.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void SetBusy(bool busy)
    {
        _email.Editable = !busy;
        _password.SetEditable(!busy);
        _submit.Disabled = busy;
        _submit.Text = busy ? "Entrando..." : "Entrar";
    }

    public void ClearPassword() => _password.Text = string.Empty;
    public void SetStatus(string message, bool error)
    {
        _status.Visible = !string.IsNullOrWhiteSpace(message);
        _status.Text = message;
        _status.Modulate = error ? new Color(1, .45f, .45f) : Colors.White;
    }

    private void Submit()
    {
        string email = _email.Text.Trim().ToLowerInvariant();
        if (email.Length == 0) { SetStatus("Preencha seu e-mail.", true); _email.GrabFocus(); return; }
        if (_password.Text.Length == 0) { SetStatus("Preencha sua senha.", true); _password.Input.GrabFocus(); return; }
        LoginRequested?.Invoke(email, _password.Text);
    }
}
