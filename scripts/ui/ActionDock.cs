using Godot;
using static HudArt;

// Draw on the actual controls so the art, mouse feedback and shortcuts share one hit area.
public partial class ActionDock : Control
{
    private const int Frame = 92;
    private static readonly string[] Keys = ["Ctrl", "Q", "H", "B", "M"];
    private static readonly Color[] Fills =
        [new("c6470b"), new("066bbc"), new("d98909"), new("c47923"), new("178b95")];
    private static readonly int[] Art = [Punch, Ki, Hunt, Bag, Map];
    private static readonly Color Glow = new("75faff");
    private readonly BaseButton[] _slots = new BaseButton[5];
    private string _skillName = "";
    private string _cooldown = "";
    private bool _hunting;
    private float _charge;
    private Color _skillColor = Glow;

    public Button Attack => (Button)_slots[0];
    public Button Skill => (Button)_slots[1];
    public Button Auto => (Button)_slots[2];
    public TextureButton Backpack => (TextureButton)_slots[3];
    public TextureButton Stages => (TextureButton)_slots[4];

    public override void _Ready()
    {
        string[] names = ["AttackButton", "SkillButton", "AutoHuntButton", "BagButton", "MapButton"];
        for (int i = 0; i < _slots.Length; i++)
        {
            int index = i;
            var button = GetNode<BaseButton>(names[i]);
            _slots[i] = button;
            button.MouseDefaultCursorShape = CursorShape.PointingHand;
            button.FocusMode = FocusModeEnum.None;
            button.Draw += () => DrawSlot(button, index);
            button.MouseEntered += RefreshHover;
            button.MouseExited += RefreshHover;
            button.ButtonDown += button.QueueRedraw;
            button.ButtonUp += button.QueueRedraw;
            if (button is Button action)
            {
                // Native text remains available to screen readers. We paint the icon and keycap.
                action.Flat = true;
                action.ClipText = true;
                action.AddThemeFontSizeOverride("font_size", 1);
                foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
                {
                    action.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
                    action.AddThemeColorOverride(state == "normal" ? "font_color" : "font_" + state + "_color", Colors.Transparent);
                }
            }
        }
        // The unavailable rooms retain their slot positions so the remaining keys never move.
        Skill.VisibilityChanged += QueueRedraw;
        Auto.VisibilityChanged += QueueRedraw;
    }

    private void RefreshHover()
    {
        foreach (var button in _slots)
            button.QueueRedraw();
    }

    public void UpdateSkill(FighterSkill skill, int ticks, string state)
    {
        _skillName = skill.Name;
        Skill.Text = $"{skill.Name} • {skill.Cost} Ki • {state}";
        _cooldown = ticks > 0 ? $"{ticks / 10f:0.0}" : state == "Pronta" ? "" : state;
        _charge = Mathf.Clamp(ticks / (skill.Cooldown * 10f), 0f, 1f);
        _skillColor = new Color(skill.Tint);
        Skill.TooltipText = $"{skill.Name} [Q]    •    {skill.Cost} Ki    •    {skill.Cooldown:0} s\n{skill.Description}\n{state}";
        Skill.QueueRedraw();
        QueueRedraw();
    }

    public void SetHunt(bool active)
    {
        _hunting = active;
        Auto.TooltipText = Auto.Text;
        Auto.QueueRedraw();
        QueueRedraw();
    }

    private static Vector2[] Edges(float w, float h, float inset, float notch)
    {
        float l = inset, r = w - inset, t = inset, b = h - inset;
        return [new(l+notch+6,t),new(r-notch,t),new(r,t+notch),new(r-6,b-notch),
            new(r-notch-6,b),new(l+notch,b),new(l,b-notch),new(l+6,t+notch)];
    }

    private static void PaintSlot(Control host, int index, bool hover, bool down, bool dim, bool lit)
    {
        float w = Frame, h = Frame;
        Color fill = dim ? new Color("203142") : Fills[index];
        Color flash = index == 1 ? Glow : Gold;
        host.DrawColoredPolygon(Edges(w,h,0,13), Ink);
        host.DrawColoredPolygon(Edges(w,h,4,11), dim ? new Color("8b9aa7") : lit || hover ? flash : Orange);
        host.DrawColoredPolygon(Edges(w,h,6,10), dim ? new Color("506274") : Paper);
        host.DrawColoredPolygon(Edges(w,h,8,9), Ink);
        host.DrawColoredPolygon(Edges(w,h,11,7), fill.Darkened(down ? .62f : .32f));
        host.DrawColoredPolygon([new(17,20),new(25,11),new(74,11),new(80,18),new(75,48),
            new(12,69)], fill);
        if (!dim)
        {
            Color streak = new Color(1,1,1,hover ? .57f : .22f);
            for (int i = 0; i < 6; i++)
            {
                float x = 22 + i * 9;
                host.DrawColoredPolygon([new(18,65),new(x,12),new(x+4,12)],streak);
            }
        }
        float shift = down ? 3 : hover ? -3 : 0;
        Color tint = dim ? new Color(.6f,.65f,.75f,.76f) : Colors.White;
        Stamp(host, Art[index], new Rect2(9, 7+shift, 74, 72), tint);
        if (lit || hover)
            host.DrawPolyline([new(8,51),new(12,14),new(22,4),new(74,4),new(88,17)],flash,4,true);
    }

    private void DrawSlot(BaseButton button, int index)
    {
        bool cooldown = index == 1 && _charge > 0;
        bool active = index == 2 && _hunting;
        bool hover = button.IsHovered() && !button.Disabled;
        PaintSlot(button, index, hover, button.ButtonPressed, button.Disabled,
            active || index == 1 && !button.Disabled);
        if (cooldown)
        {
            button.DrawRect(new Rect2(12, 12, 66, 64*_charge),new Color("071025be"));
            Caption(button, _cooldown, 0, 56, 28, Colors.White, Frame, HorizontalAlignment.Center);
        }
        if (active)
            Caption(button, "ON", 0, 62, 23, Gold, Frame, HorizontalAlignment.Center);

        Badge(button,new Rect2(17,73,58,28),Keys[index],17,active || hover);
        if (hover || index == 1 && !cooldown && _cooldown.Length > 0 || active)
        {
            string caption = index switch
            {
                0 => "Ataque",
                1 => !cooldown && _cooldown.Length > 0 ? _cooldown : _skillName,
                2 => _hunting ? "Caça ativa" : "Caça automática",
                3 => "Mochila",
                _ => "Fases"
            };
            if (hover || !System.Array.Exists(_slots, slot => slot.IsHovered()))
                Caption(button, caption, -105, -13, 20, index == 1 ? _skillColor : Gold, 300, HorizontalAlignment.Center, 7);
        }
    }

    public override void _Draw()
    {
        float w = Size.X;
        Slash(this, -35, 65, w+73, 17, 23, Ink);
        Slash(this, -26, 71, w+48, 9, 18, Orange);
        Slash(this, -58, 72, w+119, 3, 21, Paper);
        Slash(this, -17, 19, w+38, 67, 23, Ink);
        Slash(this, -11, 25, w+26, 55, 23, Orange);
        Slash(this, -6, 28, w+16, 48, 22, Ink);
        for (int i = 1; i <= 2; i++)
        {
            if (_slots[i].Visible)
                continue;
            DrawSetTransform(_slots[i].Position);
            PaintSlot(this, i, false, false, true, false);
            Badge(this, new Rect2(17,73,58,28), Keys[i], 17);
        }
        DrawSetTransform(Vector2.Zero);
    }
}
