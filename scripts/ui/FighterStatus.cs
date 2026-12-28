using Godot;
using static HudArt;

// The status and XP meters stay on the same canvas, anchored to opposite edges.
public partial class FighterStatus : Control
{
    private string _id = string.Empty;
    private string _name = string.Empty;
    private Button _profile = null!;
    private TextureRect _portrait = null!;
    private Label _level = null!;
    private ProgressBar _hp = null!;
    private ProgressBar _ki = null!;
    private ProgressBar _xp = null!;

    public Button Profile => _profile;

    public override void _Ready()
    {
        _profile = GetNode<Button>("PortraitButton");
        _portrait = _profile.GetNode<TextureRect>("Portrait");
        _level = _profile.GetNode<Label>("Level");
        _hp = Meter("HealthBar", "ff4146", "92122b");
        _ki = Meter("ManaBar", "2db9ff", "1143cd");
        _xp = Meter("ExperienceBar", "ffdb39", "f5790c");
        _profile.MouseEntered += QueueRedraw;
        _profile.MouseExited += QueueRedraw;
        _profile.ButtonDown += QueueRedraw;
        _profile.ButtonUp += QueueRedraw;
        _level.AddThemeFontOverride("font", Display);
        var ribbon = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _profile.AddChild(ribbon);
        _profile.MoveChild(ribbon, _level.GetIndex());
        ribbon.Draw += () =>
        {
            Slash(ribbon, 6, 119, 116, 36, 14, Ink);
            Slash(ribbon, 12, 123, 104, 28, 12, Gold);
            Slash(ribbon, 16, 126, 96, 19, 9, Paper);
        };
    }

    private ProgressBar Meter(string name, string bright, string dark)
    {
        var bar = GetNode<ProgressBar>($"Bars/{name}");
        var blank = new StyleBoxEmpty();
        bar.AddThemeStyleboxOverride("background", blank);
        bar.AddThemeStyleboxOverride("fill", blank);
        var label = bar.GetNode<Label>("Label");
        label.AddThemeFontOverride("font", Display);
        label.AddThemeColorOverride("font_outline_color", Ink);
        label.AddThemeConstantOverride("outline_size", 6);
        label.AddThemeFontSizeOverride("font_size", name == "HealthBar" ? 22 : 19);
        Color top = new(bright), shadow = new(dark);
        bar.Draw += () => DrawGauge(bar, top, shadow);
        return bar;
    }

    private static void DrawGauge(ProgressBar bar, Color light, Color dark)
    {
        float w = bar.Size.X, h = bar.Size.Y;
        float skew = h * .64f;
        Slash(bar, 0, 0, w, h, skew, Ink);
        Slash(bar, 5, 3, w-10, h-6, skew-3, new Color("ffe3a1"));
        Slash(bar, 9, 5, w-18, h-10, skew-6, Ink);
        Slash(bar, 11, 7, w-22, h-14, skew-8, Steel);

        float fill = (w-22-skew+8) * (float)bar.Ratio;
        if (fill <= 0)
            return;
        float bevel = skew - 8;
        Slash(bar, 11, 7, fill+bevel, h-14, bevel, dark);
        Slash(bar, 11+bevel*.42f, 7, fill+bevel*.58f, (h-14)*.58f, bevel*.58f, light);
        Slash(bar, 11+bevel*.82f, 7, fill+bevel*.18f, (h-14)*.18f, bevel*.18f, light.Lightened(.42f));
        if (fill > 19)
            Slash(bar, 11+fill-13, 7, 12+bevel, h-14, bevel, new Color(1,1,1,.18f));
    }

    public void SetFighter(CharacterDefinition fighter)
    {
        if (_id == fighter.Id && _portrait.Texture != null)
            return;
        _id = fighter.Id;
        _name = fighter.Name.ToUpperInvariant();
        _portrait.Texture = fighter.Id == CharacterRegistry.DefaultCharacterId
            ? Icon(Face) : FromCollection(fighter);
        _profile.TooltipText = $"{fighter.Name}   •   Perfil [P]";
        QueueRedraw();
    }

    private static Texture2D FromCollection(CharacterDefinition fighter) =>
        FighterPortrait.FromAtlas(GD.Load<Texture2D>(CharacterRegistry.PortraitAtlas), fighter.PortraitIndex);

    public void SetLevel(int level) => _level.Text = $"Nv. {level}";

    private static void UpdateMeter(ProgressBar bar, string prefix, long current, long maximum)
    {
        bar.MaxValue = System.Math.Max(1, maximum);
        bar.Value = current;
        bar.GetNode<Label>("Label").Text = $"{prefix} {current:N0} / {maximum:N0}";
    }

    public void SetHealth(int current, int max) => UpdateMeter(_hp, "HP", current, max);
    public void SetMana(int current, int max) => UpdateMeter(_ki, "KI", current, max);
    public void SetExperience(long current, long max) => UpdateMeter(_xp, "XP", current, max);

    public void Clear()
    {
        _id = _name = "";
        _portrait.Texture = null;
        Hide();
    }

    public override void _Draw()
    {
        // Brush streaks break up the outer edge without covering any part of the meters.
        DrawColoredPolygon([new(81,30),new(391,21),new(354,31),new(440,24),new(385,40),
            new(463,31),new(345,67),new(287,73),new(64,124)], Ink);
        DrawColoredPolygon([new(109,52),new(418,39),new(385,53),new(476,39),
            new(406,65),new(362,125),new(184,132),new(228,125),new(85,141)], Ink);
        Slash(this, 131, 24, 220, 4, 22, Orange);
        Slash(this, 372, 49, 72, 3, 17, Gold);
        Slash(this, 94, 121, 230, 4, 18, Orange);

        int fontSize = 34;
        while (fontSize > 18 && Display.GetStringSize(_name, fontSize: fontSize).X > 226)
            fontSize--;
        Caption(this, _name, 147, 55, fontSize, Colors.White, 226);
        Stamp(this, Sphere, new Rect2(157 + Display.GetStringSize(_name, fontSize: fontSize).X, 21, 39, 39));

        var center = new Vector2(82, 86);
        DrawCircle(center, 69, Ink);
        DrawCircle(center, 64, _profile.IsHovered() ? Paper : Orange);
        DrawCircle(center, 58, Ink);
        DrawCircle(center, 55, new Color("102d59"));
        DrawArc(center, 50, .24f, 3.45f, 36, new Color("286497"), 7, true);
        DrawArc(center, 61, 3f, 5.7f, 32, Gold, 3, true);
        DrawArc(center, 61, .29f, 1.28f, 16, new Color("dd4a05"), 4, true);
        DrawColoredPolygon([new(28,109),new(46,115),new(132,105),new(112,142),new(55,142)], Ink);
    }
}
