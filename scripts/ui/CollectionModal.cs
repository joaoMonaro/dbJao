using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class CollectionModal : ColorRect
{
    private static readonly CharacterDefinition[] Roster = CharacterRegistry.All.ToArray();

    private Player? _hero;
    private readonly HashSet<string> _owned = new();
    private readonly Button _choose = ActionButton("Jogar com este lutador");
    private readonly Label _ability = TextLabel(18, "ffffff");
    private readonly Label _power = TextLabel(21, "ffcd60");
    private readonly Label _rarity = TextLabel(21, "ffcd60");
    private readonly Label[] _values = new Label[4];
    private readonly Label[] _gearRates = new Label[4];
    private readonly Label[] _rates = new Label[4];
    private int _selected;
    private bool _saving;
    private readonly Label _count = TextLabel(27, "ffc65b");
    private readonly Label _name = TextLabel(30, "ffffff");
    private readonly Label _place = TextLabel(19, "74dedd");
    private readonly Label _story = TextLabel(17, "d1e1f5");
    private readonly Label _state = TextLabel(20, "ffffff");
    private readonly TextureRect _portrait = Portrait(130);
    private readonly GridContainer _grid = new() { Columns = 4 };
    private readonly Button[] _filters = new Button[3];
    private readonly List<(int Index, Button Card)> _shown = new();
    private Texture2D _atlas = null!;

    public override void _Ready()
    {
        Hide();
        Color = new Color("041027d6");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = new Theme { DefaultFont = GD.Load<Font>("res://scenes/ui/InterfaceBold.tres") };
        _atlas = GD.Load<Texture2D>(CharacterRegistry.PortraitAtlas);
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box("101e35", "456381", 30));
        center.AddChild(panel);
        var layout = new VBoxContainer();
        panel.AddChild(layout);
        layout.AddThemeConstantOverride("separation", 22);
        var header = new HBoxContainer();
        layout.AddChild(header);
        header.AddThemeConstantOverride("separation", 30);
        var title = TextLabel(36, "ffffff");
        title.Text = "Coleção de personagens";
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);
        header.AddChild(_count);
        var close = ActionButton("Fechar   [Esc]");
        close.Pressed += Close;
        header.AddChild(close);

        var body = new HBoxContainer();
        layout.AddChild(body);
        body.AddThemeConstantOverride("separation", 24);
        var gallery = new VBoxContainer();
        body.AddChild(gallery);
        gallery.AddThemeConstantOverride("separation", 18);
        var tabs = new HBoxContainer();
        gallery.AddChild(tabs);
        string[] labels = ["Todos", "Coletados", "A coletar"];
        for (int i = 0; i < labels.Length; i++)
        {
            int filter = i;
            var tab = ActionButton(labels[i]);
            tab.Pressed += () => Filter(filter);
            tabs.AddChild(tab);
            _filters[i] = tab;
        }
        gallery.AddChild(_grid);
        _grid.AddThemeConstantOverride("h_separation", 12);
        _grid.AddThemeConstantOverride("v_separation", 12);
        var detail = new PanelContainer { CustomMinimumSize = new Vector2(478, 692) };
        detail.AddThemeStyleboxOverride("panel", Box("192e4a", "345376", 22));
        body.AddChild(detail);
        var info = new VBoxContainer();
        detail.AddChild(info);
        info.AddThemeConstantOverride("separation", 9);
        var heading = new HBoxContainer();
        info.AddChild(heading);
        _place.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        heading.AddChild(_place);
        heading.AddChild(_rarity);
        info.AddChild(_portrait);
        info.AddChild(_name);
        _story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _story.SizeFlagsVertical = SizeFlags.ExpandFill;
        info.AddChild(_story);
        info.AddChild(_power);
        var table = new GridContainer { Columns = 4 };
        table.AddThemeConstantOverride("h_separation", 12);
        table.AddThemeConstantOverride("v_separation", 3);
        info.AddChild(table);
        foreach (string headingText in new[] { "ATRIBUTO", "LUTADOR", "ITENS", "FINAL" })
        {
            var caption = TextLabel(15, "a1b8d5");
            caption.Text = headingText;
            caption.HorizontalAlignment = headingText == "ATRIBUTO" ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            table.AddChild(caption);
        }
        string[] attributes = ["Ataque", "Defesa", "Vida máxima", "Ataque mágico"];
        for (int i = 0; i < attributes.Length; i++)
        {
            var label = TextLabel(19, "bad3e9");
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            table.AddChild(label);
            _rates[i] = TextLabel(19, "74dedd");
            _values[i] = TextLabel(20, "ffffff");
            _rates[i].HorizontalAlignment = HorizontalAlignment.Right;
            _values[i].HorizontalAlignment = HorizontalAlignment.Right;
            table.AddChild(_rates[i]);
            _gearRates[i] = TextLabel(19, "67e6c9");
            _gearRates[i].Name = $"GearRate{i}";
            _gearRates[i].HorizontalAlignment = HorizontalAlignment.Right;
            table.AddChild(_gearRates[i]);
            table.AddChild(_values[i]);
            label.Text = attributes[i];
        }
        _ability.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        info.AddChild(_ability);
        info.AddChild(_state);
        info.AddChild(_choose);
        _choose.Pressed += () =>
        {
            if (_hero is null || _saving)
                return;
            _saving = true;
            _choose.Disabled = true;
            _state.Text = "Salvando…";
            _hero.ChooseFighter(Roster[_selected].Id);
        };
    }

    public void Bind(Player? hero)
    {
        if (IsInstanceValid(_hero))
        {
            _hero!.CollectionReceived -= Present;
            _hero.CombatStatsChanged -= OnCombatStatsChanged;
            _hero.FighterSelectionReply -= OnSelection;
            Close();
        }
        _hero = hero;
        _saving = false;
        if (hero != null)
        {
            hero.CollectionReceived += Present;
            hero.CombatStatsChanged += OnCombatStatsChanged;
            hero.FighterSelectionReply += OnSelection;
        }
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_hero) || !_hero!.IsInsideTree())
            return;
        if (Visible && !_hero.CanTalkTo("Bulma"))
            Close();
        if (GetTree().CurrentScene?.GetNodeOrNull<Label>("Bulma/Prompt") is { } hint)
        {
            hint.GetParent<Node2D>().Visible = _hero.MapId == WorldMaps.KameHouse;
            string text = _hero.CanTalkTo("Bulma") ? "[E] Conversar" : "Coleção de personagens";
            if (hint.Text != text)
                hint.Text = text;
        }
    }

    public bool Handle(InputEvent input)
    {
        if (Visible)
        {
            if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
                Close();
            return true;
        }
        if (!IsInstanceValid(_hero) || !_hero!.CanTalkTo("Bulma"))
            return false;
        bool talk = input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.E };
        bool click = input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            && GetTree().CurrentScene.GetNodeOrNull<Node2D>("Bulma") is { } bulma
            && new Rect2(-48, -143, 96, 213).HasPoint(bulma.GetLocalMousePosition());
        if (!talk && !click)
            return false;
        _hero.TalkToBulma();
        return true;
    }

    private void Close()
    {
        if (Visible && IsInstanceValid(_hero))
            _hero!.InventoryOpen = false;
        Hide();
    }

    private void Present(string[] ids)
    {
        if (!IsInstanceValid(_hero) || !_hero!.CanTalkTo("Bulma") || _hero.InventoryOpen)
            return;
        _saving = false;
        _owned.Clear();
        _owned.UnionWith(ids);
        _hero.InventoryOpen = true;
        _count.Text = $"{Roster.Count(Owned)} / {Roster.Length} coletados";
        Filter(0);
        Show();
    }

    private bool Owned(CharacterDefinition entry) => _owned.Contains(entry.Id);

    private void Filter(int filter)
    {
        for (int i = 0; i < _filters.Length; i++)
            _filters[i].AddThemeStyleboxOverride("normal", i == filter
                ? Box("126963", "62e1cf", 12) : Box("223956", "334e70", 12));

        foreach (Node child in _grid.GetChildren())
        {
            _grid.RemoveChild(child);
            child.QueueFree();
        }
        _shown.Clear();
        for (int i = 0; i < Roster.Length; i++)
        {
            bool owned = Owned(Roster[i]);
            if ((filter == 1 && !owned) || (filter == 2 && owned))
                continue;
            int index = i;
            var card = new Button { CustomMinimumSize = new Vector2(200, 246) };
            var ability = Roster[i].Skill;
            card.TooltipText = $"{ability.Name}   •   {ability.Cost} Ki   •   {ability.Cooldown:0} s\n{ability.Description}";
            card.Pressed += () => Select(index);
            _grid.AddChild(card);
            _shown.Add((index, card));
            var stack = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            card.AddChild(stack);
            stack.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 10);
            var icon = Portrait(132);
            icon.Texture = Art(i);
            if (!owned)
                icon.Modulate = new Color("a5b5cb");
            stack.AddChild(icon);
            var name = TextLabel(20, "ffffff");
            name.Text = Roster[i].Name;
            name.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(name);
            var tier = Tier(Roster[i].Rarity);
            var rarity = TextLabel(15, tier.Color);
            rarity.Text = tier.Name;
            rarity.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(rarity);
            var status = TextLabel(16, owned ? "67e6c9" : "bdcbe0");
            status.Text = owned ? "COLETADO" : "A COLETAR";
            status.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(status);
        }
        if (_shown.Count == 0)
        {
            var empty = TextLabel(23, "bad3e9");
            empty.Text = filter == 1 ? "Sua coleção está vazia." : "Coleção completa!";
            _grid.AddChild(empty);
        }
        _grid.GetParent<Control>().CustomMinimumSize = new Vector2(836, 0);
        int active = _shown.FindIndex(card => Roster[card.Index].Id == _hero!.ActiveCharacterId);
        Select(_shown.Count == 0 ? 0 : _shown[System.Math.Max(active, 0)].Index);
    }

    private void OnSelection(string message)
    {
        _saving = false;
        if (!Visible)
            return;
        RefreshDetails();
        _state.Text = message;
    }

    private static (string Name, string Color) Tier(FighterRarity tier) => tier switch
    {
        FighterRarity.Common => ("Comum", "d2e0f2"),
        FighterRarity.Uncommon => ("Incomum", "67e6b0"),
        FighterRarity.Rare => ("Raro", "66c8ff"),
        FighterRarity.Epic => ("Épico", "d3a1ff"),
        FighterRarity.Legendary => ("Lendário", "ffbe45"),
        _ => throw new System.ArgumentOutOfRangeException(nameof(tier))
    };

    private void Select(int index)
    {
        _selected = index;
        foreach (var (id, card) in _shown)
            card.AddThemeStyleboxOverride("normal", id == index
                ? Box("314661", "ffc65b", 6) : Box("1c304c", "344f6e", 6));
        RefreshDetails();
    }

    private void OnCombatStatsChanged(string name, long attack, long defense, long magic)
    {
        if (Visible && !_saving)
            RefreshDetails();
    }

    private void RefreshDetails()
    {
        if (_hero is null)
            return;
        int index = _selected;
        var entry = Roster[index];
        _portrait.Texture = Art(index);
        _name.Text = entry.Name;
        _place.Text = entry.Region.ToUpperInvariant();
        _story.Text = entry.Story;
        var tier = Tier(entry.Rarity);
        _rarity.Text = tier.Name.ToUpperInvariant();
        _rarity.AddThemeColorOverride("font_color", new Color(tier.Color));
        _power.Text = $"Poder da conta   {_hero.BaseBattlePower:N0}";
        var stats = _hero.PreviewStats(entry);
        void Stat(int row, GearStat attribute, decimal multiplier, long final)
        {
            _rates[row].Text = $"{multiplier * 100m:0}%";
            GearMultiplier.Show(_gearRates[row], _hero.EquippedItems, attribute);
            _values[row].Text = final.ToString("N0");
        }
        Stat(0, GearStat.Attack, entry.AttackMultiplier, stats.Attack);
        Stat(1, GearStat.Defense, entry.DefenseMultiplier, stats.Defense);
        Stat(2, GearStat.MaxHealth, entry.MaxHealthMultiplier, stats.MaxHealth);
        Stat(3, GearStat.KiAttack, entry.KiAttackMultiplier, stats.KiAttack);
        var skill = entry.Skill;
        _ability.Text = $"{skill.Name}   •   {skill.Cost} Ki   •   {skill.Cooldown:0} s\n{skill.Description}";
        _ability.AddThemeColorOverride("font_color", new Color(skill.Tint));
        bool active = _hero.ActiveCharacterId == entry.Id;
        _choose.Disabled = !Owned(entry) || active || _saving;
        _choose.Text = active ? "Em campo" : Owned(entry) ? "Jogar com " + entry.Name : "Ainda não coletado";
        _state.Text = $"{entry.Style}   •   {entry.TotalPercent}% no total";
        _state.AddThemeColorOverride("font_color", new Color(Owned(entry) ? "67e6c9" : "ffcd60"));
    }

    private AtlasTexture Art(int index) =>
        FighterPortrait.FromAtlas(_atlas, Roster[index].PortraitIndex);

    private static TextureRect Portrait(int size) => new()
    {
        CustomMinimumSize = new Vector2(0, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = MouseFilterEnum.Ignore
    };

    private static Label TextLabel(int size, string color)
    {
        var label = new Label { MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    private static Button ActionButton(string text)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(158, 48) };
        button.AddThemeFontSizeOverride("font_size", 19);
        button.AddThemeStyleboxOverride("normal", Box("253d5a", "395574", 12));
        button.AddThemeStyleboxOverride("hover", Box("345372", "94def4", 12));
        return button;
    }

    private static StyleBoxFlat Box(string fill, string line, int margin)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(line) };
        box.SetCornerRadiusAll(14);
        box.SetBorderWidthAll(2);
        box.SetContentMarginAll(margin);
        return box;
    }
}
