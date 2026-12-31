using Godot;
using static HudArt;

// NpcBase feeds the existing ProgressBar from HealthChanged. Only its presentation differs.
public partial class EnemyHealthBar : ProgressBar
{
    private static readonly System.Globalization.CultureInfo Portuguese =
        System.Globalization.CultureInfo.GetCultureInfo("pt-BR");

    public bool BossStyle => Owner is StageEnemy { IsStageBoss: true };

    public override void _Draw()
    {
        float w = Size.X, h = Size.Y;
        float skew = h * .6f;
        bool boss = BossStyle;
        float inset = boss ? 5 : 3;
        Color edge = boss ? Gold : Paper;

        Slash(this, 0, 0, w, h, skew, Ink);
        Slash(this, inset, 2, w - 2 * inset, h - 4, skew - 2, edge);
        Slash(this, inset * 2, 3, w - 4 * inset, h - 6, skew - 3, Ink);
        float start = boss ? 72 : 3 * inset;
        FillGauge(this, new Rect2(start, 4, w - start - 3 * inset, h - 8),
            skew - 5, HealthLight, HealthShadow);
        if (!boss)
            return;

        // Keep the rank on its own tab so it never covers the last few HP.
        Slash(this, 6, 2, 77, h - 4, skew - 2, Gold);
        Slash(this, 7, h - 7, 64, 5, 3, Orange);
        Caption(this, "CHEFE", 6, h / 2 + 5, 15, Ink, 75, HorizontalAlignment.Center, 0);
        string hp = string.Create(Portuguese, $"{Value:N0} / {MaxValue:N0}");
        Caption(this, hp, start, h / 2 + 6, 17, Colors.White,
            w - start - 3 * inset, HorizontalAlignment.Center, 5);
    }
}
