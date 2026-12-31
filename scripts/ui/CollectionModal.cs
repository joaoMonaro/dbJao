using Godot;
using System.Collections.Generic;
using System.Linq;
using static HudArt;

public partial class CollectionModal : ColorRect
{
    private static readonly CharacterDefinition[] Roster = CharacterRegistry.All.ToArray();

    private Player? _hero;
    private readonly HashSet<string> _owned = new();
    private readonly Button _choose = new() { CustomMinimumSize = new Vector2(158, 48) };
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
    private readonly List<(int Index, Button Card, Label Status)> _shown = new();
    private Texture2D _atlas = null!;
    private readonly PanelContainer _detail = new() { CustomMinimumSize = new Vector2(536, 660) };
    private readonly VBoxContainer _emptyView = new()
    {
        SizeFlagsVertical = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center
    };
    private readonly Label _empty = new();

    public override void _Ready()
    {
        Hide();
        Color = new Color("040a19af");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = new Theme { DefaultFont = Bold };
        _atlas = GD.Load<Texture2D>(CharacterRegistry.PortraitAtlas);
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer();
        ModalArt.Frame(panel, 25);
        center.AddChild(panel);
        var layout = new VBoxContainer();
        panel.AddChild(layout);
        layout.AddThemeConstantOverride("separation", 22);
        var header = new HBoxContainer();
        layout.AddChild(header);
        Texture2D bulma = FighterPortrait.Load(CharacterRegistry.Get("bulma"));
        ModalArt.Heading(header, bulma);
        var title = new Label();
        ModalArt.Text(title, Paper, 36);
        ModalArt.Text(_count, Gold, 24);
        title.Text = "Coleção de personagens";
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);
        header.AddChild(_count);
        var close = new Button { Text = "Fechar   [Esc]" };
        ModalArt.ButtonStyle(close, true);
        close.Pressed += Close;
        header.AddChild(close);

        const int galleryWidth = 836;
        const int gap = 24;
        var body = new HBoxContainer
        {
            CustomMinimumSize = new Vector2(galleryWidth + gap + _detail.CustomMinimumSize.X, _detail.CustomMinimumSize.Y)
        };
        layout.AddChild(body);
        body.AddThemeConstantOverride("separation", gap);
        var gallery = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddChild(gallery);
        gallery.AddThemeConstantOverride("separation", 18);
        var tabs = new HBoxContainer();
        gallery.AddChild(tabs);
        string[] labels = ["Todos", "Coletados", "A coletar"];
        for (int i = 0; i < labels.Length; i++)
        {
            int filter = i;
            var tab = new Button { Text = labels[i], CustomMinimumSize = new Vector2(158, 48) };
            tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            tab.Pressed += () => Filter(filter);
            tabs.AddChild(tab);
            _filters[i] = tab;
        }
        gallery.AddChild(_grid);
        _grid.AddThemeConstantOverride("h_separation", 12);
        _grid.AddThemeConstantOverride("v_separation", 12);
        gallery.CustomMinimumSize = new Vector2(galleryWidth, 0);
        gallery.AddChild(_emptyView);
        var illustration = new Control { CustomMinimumSize = new Vector2(0, 270) };
        ModalArt.Showcase(illustration, true);
        _emptyView.AddChild(illustration);
        var guide = Portrait(240);
        guide.Texture = bulma;
        illustration.AddChild(guide);
        guide.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 12);
        ModalArt.Text(_empty, Gold, 30);
        _empty.HorizontalAlignment = HorizontalAlignment.Center;
        _emptyView.AddChild(_empty);
        _detail.AddThemeStyleboxOverride("panel", ModalArt.Box(new Color("0b1427"), new Color("395e8a"), 22));
        body.AddChild(_detail);
        var info = new VBoxContainer();
        _detail.AddChild(info);
        info.AddThemeConstantOverride("separation", 8);
        var heading = new HBoxContainer();
        heading.AddThemeConstantOverride("separation", 16);
        info.AddChild(heading);
        var display = new Control { CustomMinimumSize = new Vector2(142, 142) };
        ModalArt.Showcase(display, true);
        heading.AddChild(display);
        display.AddChild(_portrait);
        _portrait.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 6);
        var identity = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center
        };
        heading.AddChild(identity);
        ModalArt.Text(_place, ModalArt.Blue, 16);
        ModalArt.Text(_name, Colors.White, 28);
        ModalArt.Text(_rarity, Gold, 18);
        identity.AddChild(_place);
        identity.AddChild(_name);
        identity.AddChild(_rarity);
        _name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _place.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _story.SizeFlagsVertical = SizeFlags.ExpandFill;
        info.AddChild(_story);
        info.AddChild(_power);
        var table = new GridContainer { Columns = 4 };
        table.AddThemeConstantOverride("h_separation", 12);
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
        ModalArt.Attributes(table, 7);
        var technique = new PanelContainer();
        technique.AddThemeStyleboxOverride("panel", ModalArt.Box(new Color("172b49"), Ink, 12));
        info.AddChild(technique);
        _ability.CustomMinimumSize = new Vector2(0, 68);
        _ability.VerticalAlignment = VerticalAlignment.Center;
        _ability.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        technique.AddChild(_ability);
        _state.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        info.AddChild(_state);
        ModalArt.ButtonStyle(_choose);
        info.AddChild(_choose);
        _choose.Pressed += () =>
        {
            if (_hero is null || _saving || _shown.Count == 0)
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
            ModalArt.ButtonStyle(_filters[i], i != filter);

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
            var card = new Button { CustomMinimumSize = new Vector2(200, 264) };
            var ability = Roster[i].Skill;
            card.TooltipText = $"{ability.Name}   •   {ability.Cost} Ki   •   {ability.Cooldown:0} s\n{ability.Description}";
            card.Pressed += () => Select(index);
            card.AccessibilityName = Roster[i].Name;
            card.MouseDefaultCursorShape = CursorShape.PointingHand;
            card.AddThemeStyleboxOverride("hover", ModalArt.Box(new Color("244c88"), Paper, 6));
            card.AddThemeStyleboxOverride("pressed", ModalArt.Box(Ink, Orange, 6));
            card.AddThemeStyleboxOverride("focus", ModalArt.Box(Colors.Transparent, Paper, 0, 2));
            _grid.AddChild(card);
            var stack = new VBoxContainer
            {
                MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center
            };
            card.AddChild(stack);
            stack.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 10);
            stack.AddThemeConstantOverride("separation", 4);
            var tier = Tier(Roster[i].Rarity);
            var art = new Control { CustomMinimumSize = new Vector2(0, 145), MouseFilter = MouseFilterEnum.Ignore };
            stack.AddChild(art);
            Color accent = new Color(tier.Color);
            ModalArt.Showcase(art, accent, accent.Darkened(.64f));
            var icon = Portrait(132);
            icon.Texture = Art(i);
            if (!owned)
                icon.Modulate = new Color("a5b5cb");
            art.AddChild(icon);
            icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 5);
            var name = TextLabel(20, "ffffff");
            name.Text = Roster[i].Name;
            name.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(name);
            var rarity = TextLabel(16, tier.Color);
            rarity.Text = tier.Name;
            rarity.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(rarity);
            var status = TextLabel(15, "ffffff");
            status.CustomMinimumSize = new Vector2(0, 28);
            status.VerticalAlignment = VerticalAlignment.Center;
            status.AddThemeStyleboxOverride("normal", ModalArt.Box(new Color("142b48"), Ink, 0, 1));
            status.HorizontalAlignment = HorizontalAlignment.Center;
            stack.AddChild(status);
            _shown.Add((index, card, status));
        }
        _empty.Text = filter == 1 ? "Sua coleção está vazia." : "Coleção completa!";
        _grid.Visible = _shown.Count != 0;
        _emptyView.Visible = _shown.Count == 0;
        _detail.Visible = !_emptyView.Visible;
        if (_emptyView.Visible)
            return;

        int active = _shown.FindIndex(card => Roster[card.Index].Id == _hero!.ActiveCharacterId);
        Select(_shown[System.Math.Max(active, 0)].Index);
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
        foreach (var (id, card, _) in _shown)
        {
            bool selected = id == index;
            Color background = selected ? new Color("372237") : Ink;
            Color edge = selected ? Gold : new Color("385780");
            card.AddThemeStyleboxOverride("normal", ModalArt.Box(background, edge, 6, 4));
        }
        RefreshDetails();
    }

    private void OnCombatStatsChanged(string name, long attack, long defense, long magic)
    {
        if (Visible && !_saving)
            RefreshDetails();
    }

    private void RefreshDetails()
    {
        if (_hero is null || _shown.Count == 0)
            return;
        int index = _selected;
        var entry = Roster[index];
        foreach (var (id, _, status) in _shown)
        {
            bool current = Roster[id].Id == _hero.ActiveCharacterId;
            bool owned = Owned(Roster[id]);
            status.Text = current ? "EM CAMPO" : owned ? "COLETADO" : "A COLETAR";
            status.AddThemeColorOverride("font_color", current ? Gold : owned ? ModalArt.Blue : new Color("bdcbe0"));
        }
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
            GearMultiplier.Show(_gearRates[row], _hero.EquippedSignature, attribute);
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

    private Texture2D Art(int index) =>
        Roster[index].Id == CharacterRegistry.DefaultCharacterId
            ? Icon(Face) : FighterPortrait.FromAtlas(_atlas, Roster[index].PortraitIndex);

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
}
