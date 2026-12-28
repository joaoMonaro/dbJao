using Godot;
using static HudArt;
using System;

public partial class PlayerProfileModal : Control
{
    private Button _closeButton = null!;
    private Label _characterName = null!;
    private TextureRect _portrait = null!;
    private Label _battlePowerValue = null!;
    private Label _levelValue = null!;
    private Label _resetValue = null!;
    private Label _attackValue = null!;
    private Label _defenseValue = null!;
    private Label _kiAttackValue = null!;
    private Label _maxHealthValue = null!;
    private Label _attackGear = null!;
    private Label _defenseGear = null!;
    private Label _kiAttackGear = null!;
    private Label _maxHealthGear = null!;
    private Label _attackMultiplier = null!;
    private Label _defenseMultiplier = null!;
    private Label _kiAttackMultiplier = null!;
    private Label _maxHealthMultiplier = null!;
    private ProgressBar _experienceBar = null!;
    private Label _experienceLabel = null!;
    private Player? _player;
    private string _portraitCharacterId = string.Empty;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        _closeButton = GetNode<Button>(
            "ProfilePanel/MarginContainer/Content/Header/CloseButton");
        _characterName = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Header/Identity/CharacterName");
        _portrait = GetNode<TextureRect>(
            "ProfilePanel/MarginContainer/Content/Overview/PortraitFrame/Portrait");
        _battlePowerValue = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Overview/Progression/BattlePowerValue");
        _levelValue = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Overview/Progression/LevelReset/LevelValue");
        _resetValue = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Overview/Progression/LevelReset/ResetValue");
        _attackValue = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/AttackValue");
        _defenseValue = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/DefenseValue");
        _kiAttackValue = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/KiAttackValue");
        _maxHealthValue = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/MaxHealthValue");
        _attackGear = GetNode<Label>("ProfilePanel/MarginContainer/Content/Attributes/AttackGearMultiplier");
        _defenseGear = GetNode<Label>("ProfilePanel/MarginContainer/Content/Attributes/DefenseGearMultiplier");
        _kiAttackGear = GetNode<Label>("ProfilePanel/MarginContainer/Content/Attributes/KiAttackGearMultiplier");
        _maxHealthGear = GetNode<Label>("ProfilePanel/MarginContainer/Content/Attributes/MaxHealthGearMultiplier");
        _attackMultiplier = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/AttackMultiplier");
        _defenseMultiplier = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/DefenseMultiplier");
        _kiAttackMultiplier = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/KiAttackMultiplier");
        _maxHealthMultiplier = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/Attributes/MaxHealthMultiplier");
        _experienceBar = GetNode<ProgressBar>(
            "ProfilePanel/MarginContainer/Content/ExperienceBar");
        _experienceLabel = GetNode<Label>(
            "ProfilePanel/MarginContainer/Content/ExperienceBar/Label");

        StyleProfile();
        _closeButton.Pressed += Close;
        Visible = false;
    }

    public override void _ExitTree()
    {
        _closeButton.Pressed -= Close;
        UnbindPlayer();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!Visible || input is not InputEventKey key
            || !key.Pressed || key.Echo || key.Keycode != Key.Escape)
        {
            return;
        }

        Close();
        GetViewport().SetInputAsHandled();
    }

    public void Bind(Player? player)
    {
        if (_player == player)
            return;

        UnbindPlayer();
        _player = player;
        if (!GodotObject.IsInstanceValid(_player))
            return;

        _player!.HealthChanged += OnHealthChanged;
        _player.ExperienceChanged += OnExperienceChanged;
        _player.ProgressionChanged += OnProgressionChanged;
        _player.BattlePowerChanged += OnBattlePowerChanged;
        _player.CombatStatsChanged += OnCombatStatsChanged;
        _player.TreeExiting += OnPlayerExiting;
        RefreshAll();
    }

    public void Open()
    {
        if (!GodotObject.IsInstanceValid(_player))
            return;

        RefreshAll();
        Visible = true;
        _closeButton.GrabFocus();
    }

    public void Close()
    {
        Visible = false;
        _closeButton.ReleaseFocus();
    }

    private void RefreshAll()
    {
        if (!GodotObject.IsInstanceValid(_player))
            return;

        Player player = _player!;
        OnHealthChanged(player.CurrentHealth, player.MaxHealth);
        OnExperienceChanged(player.CurrentExperience, player.MaxExperience);
        OnProgressionChanged(player.Level, player.Reset);
        OnBattlePowerChanged(player.BaseBattlePower);
        CombatStats stats = player.CurrentCombatStats;
        OnCombatStatsChanged(
            player.ActiveCharacterDefinition.Name,
            stats.Attack,
            stats.Defense,
            stats.KiAttack);
    }

    private void OnHealthChanged(int current, int maximum)
    {
        _maxHealthValue.Text = maximum.ToString("N0");
    }

    private void OnExperienceChanged(long current, long maximum)
    {
        _experienceBar.MaxValue = maximum > 0 ? maximum : 1;
        _experienceBar.Value = current;
        _experienceLabel.Text = $"{current:N0} / {maximum:N0} XP";
    }

    private void OnProgressionChanged(int level, long reset)
    {
        _levelValue.Text = $"NÍVEL {level}";
        _resetValue.Text = $"RESET {reset}";
    }

    private void OnBattlePowerChanged(long baseBattlePower)
    {
        _battlePowerValue.Text = baseBattlePower.ToString("N0");
    }

    private void OnCombatStatsChanged(
        string characterName,
        long attack,
        long defense,
        long kiAttack)
    {
        _characterName.Text = characterName.ToUpperInvariant();
        _attackValue.Text = attack.ToString("N0");
        _defenseValue.Text = defense.ToString("N0");
        _kiAttackValue.Text = kiAttack.ToString("N0");

        if (!GodotObject.IsInstanceValid(_player))
            return;

        CharacterDefinition definition = _player!.ActiveCharacterDefinition;
        _attackMultiplier.Text = FormatMultiplier(definition.AttackMultiplier);
        _defenseMultiplier.Text = FormatMultiplier(definition.DefenseMultiplier);
        _kiAttackMultiplier.Text = FormatMultiplier(definition.KiAttackMultiplier);
        _maxHealthMultiplier.Text = FormatMultiplier(definition.MaxHealthMultiplier);
        GearMultiplier.Show(_attackGear, _player.EquippedItems, GearStat.Attack);
        GearMultiplier.Show(_defenseGear, _player.EquippedItems, GearStat.Defense);
        GearMultiplier.Show(_kiAttackGear, _player.EquippedItems, GearStat.KiAttack);
        GearMultiplier.Show(_maxHealthGear, _player.EquippedItems, GearStat.MaxHealth);
        LoadPortrait(definition);
    }

    private void StyleProfile()
    {
        var panel = GetNode<PanelContainer>("ProfilePanel");
        var content = panel.GetNode<VBoxContainer>("MarginContainer/Content");
        ModalArt.Frame(panel);
        content.AddThemeConstantOverride("separation", 14);
        ModalArt.Heading(content.GetNode<HBoxContainer>("Header"), Sphere);
        ModalArt.ButtonStyle(_closeButton);
        _closeButton.CustomMinimumSize = new Vector2(52, 48);
        ModalArt.Text(_characterName, Colors.White, 34);
        ModalArt.Text(content.GetNode<Label>("Header/Identity/ActiveLabel"), Gold, 16);
        var frame = content.GetNode<PanelContainer>("Overview/PortraitFrame");
        ModalArt.Showcase(frame, true);
        frame.AddThemeStyleboxOverride("panel", ModalArt.Box(Colors.Transparent, Colors.Transparent, 10, 0));
        _portrait.TextureFilter = TextureFilterEnum.Linear;
        ModalArt.Text(_battlePowerValue, Gold, 42);
        ModalArt.Text(_levelValue, Paper, 20);
        ModalArt.Text(_resetValue, ModalArt.Blue, 20);
        var grid = content.GetNode<GridContainer>("Attributes");
        grid.AddThemeConstantOverride("v_separation", 10);
        for (int i = 0; i < grid.GetChildCount(); i++)
        {
            var label = grid.GetChild<Label>(i);
            Color color = (i % 4) switch { 1 => Gold, 2 => ModalArt.Blue, _ => Colors.White };
            ModalArt.Text(label, i < 4 ? Paper : color, i < 4 ? 16 : 19);
        }
        grid.Draw += () =>
        {
            for (int i = 0; i < grid.GetChildCount(); i += 4)
            {
                var label = grid.GetChild<Label>(i);
                var row = new Rect2(-6, label.Position.Y-3, grid.Size.X+12, label.Size.Y+6);
                grid.DrawRect(row, i == 0 ? Ink : i % 8 == 0 ? new Color("20385b") : new Color("192f50"));
                grid.DrawRect(new Rect2(row.Position, new Vector2(3, row.Size.Y)), i == 0 ? Gold : Orange);
            }
        };
        ModalArt.Text(content.GetNode<Label>("AttributesTitle"), Gold, 18);
        ModalArt.Text(content.GetNode<Label>("ExperienceTitle"), Gold, 17);
        _experienceBar.AddThemeStyleboxOverride("background", ModalArt.Box(Ink, Orange, 0, 2));
        _experienceBar.AddThemeStyleboxOverride("fill", ModalArt.Box(Orange, Gold, 0, 2));
        ModalArt.Text(_experienceLabel, Colors.White, 17);
        _experienceLabel.AddThemeColorOverride("font_outline_color", Ink);
        _experienceLabel.AddThemeConstantOverride("outline_size", 5);
    }

    private void LoadPortrait(CharacterDefinition definition)
    {
        if (_portraitCharacterId == definition.Id && _portrait.Texture is not null)
            return;

        _portraitCharacterId = definition.Id;
        if (!ResourceLoader.Exists(definition.PortraitTexturePath))
        {
            GD.PushError(
                $"[HUD] Portrait não encontrado para {definition.Id}: "
                + definition.PortraitTexturePath);
            _portrait.Texture = null;
            return;
        }

        _portrait.Texture = definition.Id == CharacterRegistry.DefaultCharacterId
            ? Icon(Face) : FighterPortrait.Load(definition);
    }

    private void OnPlayerExiting()
    {
        Close();
        UnbindPlayer();
    }

    private void UnbindPlayer()
    {
        if (!GodotObject.IsInstanceValid(_player))
        {
            _portrait.Texture = null;
            _portraitCharacterId = string.Empty;
            _player = null;
            return;
        }

        _player!.HealthChanged -= OnHealthChanged;
        _player.ExperienceChanged -= OnExperienceChanged;
        _player.ProgressionChanged -= OnProgressionChanged;
        _player.BattlePowerChanged -= OnBattlePowerChanged;
        _player.CombatStatsChanged -= OnCombatStatsChanged;
        _player.TreeExiting -= OnPlayerExiting;
        _portrait.Texture = null;
        _portraitCharacterId = string.Empty;
        _player = null;
    }

    private static string FormatMultiplier(decimal multiplier) =>
        $"{multiplier * 100m:0.##}%";
}
