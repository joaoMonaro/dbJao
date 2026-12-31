using Godot;
using System;
using static HudArt;

public partial class FloatingDamageNumber : Node2D
{
    public static readonly Color DealtDamageColor = Colors.White;
    public static readonly Color ReceivedDamageColor = HealthLight;

    [Export] public float RiseDistance { get; set; } = 42.0f;
    [Export] public float LifetimeSeconds { get; set; } = 0.85f;
    [Export] public float FadeDelaySeconds { get; set; } = 0.25f;

    private Color _accent;
    private float _direction;

    public Label DamageLabel { get; private set; } = null!;

    public override void _Ready()
    {
        DamageLabel = GetNode<Label>("DamageLabel");
        DamageLabel.AddThemeFontOverride("font", Display);
        DamageLabel.AddThemeColorOverride("font_outline_color", Ink);
    }

    public void ShowDamage(long amount, bool isReceivedDamage, float side = 1, bool bossHit = false)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        if (!float.IsFinite(RiseDistance) || RiseDistance <= 0.0f)
            throw new InvalidOperationException("A distância do número de dano deve ser positiva.");

        if (!float.IsFinite(LifetimeSeconds) || LifetimeSeconds <= 0.0f)
            throw new InvalidOperationException("A duração do número de dano deve ser positiva.");

        _direction = side < 0 ? -1 : 1;
        _accent = isReceivedDamage ? HealthLight : Gold;
        DamageLabel.Text = amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        DamageLabel.Modulate = isReceivedDamage ? ReceivedDamageColor : DealtDamageColor;
        DamageLabel.ResetSize();
        DamageLabel.Position = -DamageLabel.Size / 2;
        QueueRedraw();

        // The impact and its lettering share one pivot, including for large damage values.
        // Keep the boss bar and charge warning visible throughout the animation.
        float lift = bossHit ? 110 : isReceivedDamage ? 48 : 0;
        Position += new Vector2(18 * _direction, -lift);
        RotationDegrees = _direction * -5;
        Vector2 fittedScale = Vector2.One * Mathf.Min(1, 240 / DamageLabel.Size.X);
        Scale = fittedScale * .68f;
        float delay = Mathf.Clamp(FadeDelaySeconds, 0, LifetimeSeconds);
        float pop = Mathf.Min(.2f, LifetimeSeconds * .4f);
        var animation = CreateTween().SetParallel();
        animation.TweenProperty(this, "position", Position + new Vector2(32 * _direction, -RiseDistance),
            LifetimeSeconds).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        animation.TweenProperty(this, "scale", fittedScale * 1.18f, pop * .36f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        animation.TweenProperty(this, "scale", fittedScale, pop * .64f).SetDelay(pop * .36f);
        animation.TweenProperty(this, "modulate:a", 0f, LifetimeSeconds - delay).SetDelay(delay);
        animation.Chain().TweenCallback(Callable.From(QueueFree));
    }

    public override void _Draw()
    {
        float width = DamageLabel.Size.X;
        float left = -width / 2;
        Slash(this, left - 14, 7, width + 27, 14, 14, Ink);
        Slash(this, left - 11, 10, width + 21, 8, 10, _accent);
        Slash(this, left - 17, 19, width * .8f + 13, 3, 7, Orange);

        // The short speed marks trail the number on the side nearest the impact.
        DrawSetTransform(Vector2.Zero, 0, new Vector2(_direction, 1));
        Slash(this, left - 30, -10, 30, 8, 9, Ink);
        Slash(this, left - 24, -8, 22, 4, 5, _accent);
        Slash(this, left - 24, 0, 19, 5, 7, Ink);
        Slash(this, left - 19, 1, 13, 3, 4, Paper);
        DrawSetTransform(Vector2.Zero);
    }
}
