using Godot;

public partial class EquipmentModal : ColorRect
{
    private Player? _hero;
    private bool _shop;
    private bool _busy;
    private readonly Label _title = Caption(36, "ffffff");
    private readonly Label _wallet = Caption(26, "ffcd60");
    private readonly Label _note = Caption(20, "bad3e9");
    private readonly HBoxContainer _cards = new();
    private readonly Button _switch = new();

    public override void _Ready()
    {
        Hide();
        Color = new Color("041025cf");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = new Theme { DefaultFont = GD.Load<Font>("res://scenes/ui/InterfaceBold.tres") };
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box("101e35", "476181", 30));
        center.AddChild(panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 22);
        panel.AddChild(content);
        var header = new HBoxContainer();
        content.AddChild(header);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_title);
        header.AddChild(_wallet);
        var close = new Button { Text = "Fechar   [Esc]" };
        StyleButton(close, "304461");
        close.Pressed += Close;
        header.AddChild(close);
        header.AddThemeConstantOverride("separation", 26);
        content.AddChild(_cards);
        _cards.AddThemeConstantOverride("separation", 16);
        var footer = new HBoxContainer();
        content.AddChild(footer);
        _note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        footer.AddChild(_note);
        StyleButton(_switch, "304461");
        _switch.Pressed += () => Open(!_shop);
        footer.AddChild(_switch);
    }

    private static Label Caption(int size, string color)
    {
        var label = new Label { VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    private static StyleBoxFlat Box(string fill, string border, int padding)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(border) };
        box.SetCornerRadiusAll(14);
        box.SetBorderWidthAll(2);
        box.SetContentMarginAll(padding);
        return box;
    }

    private static void StyleButton(Button button, string color)
    {
        button.CustomMinimumSize = new Vector2(164, 50);
        button.AddThemeFontSizeOverride("font_size", 19);
        button.AddThemeStyleboxOverride("normal", Box(color, color, 10));
        button.AddThemeStyleboxOverride("hover", Box(color, "ffffff", 10));
        button.AddThemeStyleboxOverride("pressed", Box("152740", "ffcd60", 10));
        button.AddThemeStyleboxOverride("disabled", Box("13243c", "314766", 10));
        button.AddThemeColorOverride("font_disabled_color", new Color("aabed5"));
    }

    public void Bind(Player? hero)
    {
        if (IsInstanceValid(_hero))
        {
            Close();
            _hero!.InventoryReply -= OnReply;
        }
        _hero = hero;
        if (hero != null)
            hero.InventoryReply += OnReply;
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_hero) || !_hero!.IsInsideTree())
            return;
        if (Visible && (!_hero.CanAct || (_shop && !_hero.NearKame)))
            Close();
        if (_hero.GetTree().CurrentScene?.GetNodeOrNull<Label>("MasterKame/Prompt") is { } prompt)
        {
            prompt.GetParent<Node2D>().Visible = _hero.MapId == WorldMaps.KameHouse;
            string hint = _hero.NearKame ? "[E] Conversar" : "Loja de equipamentos";
            if (prompt.Text != hint)
                prompt.Text = hint;
        }
    }

    public bool Handle(InputEvent input)
    {
        if (!IsInstanceValid(_hero))
            return false;
        if (input is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (Visible && key.Keycode is Key.Escape or Key.B)
                Close();
            else if (!Visible && key.Keycode == Key.B)
                Open(false);
            else if (!Visible && key.Keycode == Key.E && _hero!.NearKame)
                Open(true);
            else
                return Visible;
            return true;
        }
        if (!Visible && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            && _hero!.NearKame && GetTree().CurrentScene.GetNodeOrNull<Node2D>("MasterKame") is { } npc
            && new Rect2(-52, -143, 104, 213).HasPoint(npc.GetLocalMousePosition()))
        {
            Open(true);
            return true;
        }
        return Visible;
    }

    public void Open(bool shop)
    {
        if (!IsInstanceValid(_hero) || !_hero!.CanAct || _busy || (shop && !_hero.NearKame))
            return;
        _shop = shop;
        _hero.InventoryOpen = true;
        Show();
        Request(shop ? GearAction.Talk : GearAction.OpenBag);
    }

    private void Close()
    {
        Hide();
        if (IsInstanceValid(_hero))
            _hero!.InventoryOpen = false;
        _busy = false;
    }

    private void Request(GearAction action, int id = -1)
    {
        if (_busy || _hero is null)
            return;
        _busy = true;
        if (action is GearAction.Talk or GearAction.OpenBag)
        {
            _wallet.Text = "…";
            _cards.Hide();
            _switch.Hide();
            _title.Text = _shop ? "Loja do Mestre Kame" : "Mochila";
            _note.Text = "Consultando a mochila…";
        }
        else
            Render("Aguarde…", true);
        _hero.SendGearRequest(action, id);
    }

    private void OnReply(int action, string message, bool success)
    {
        if (action >= 0)
            _busy = false;
        if (Visible && !_busy)
        {
            _cards.Show();
            Render(message, success);
        }
    }

    private void Render(string message, bool success)
    {
        InventoryState bag = _hero!.Inventory;
        _title.Text = _shop ? "Loja do Mestre Kame" : "Mochila";
        _wallet.Text = $"{bag.Zeni:N0} Zeni";
        _switch.Visible = _hero.NearKame;
        _switch.Disabled = _busy;
        _switch.Text = _shop ? "Mochila" : "Loja do Kame";
        _note.Text = message.Length > 0 ? message : _shop
            ? "Derrote inimigos para ganhar Zeni." : "As peças equipadas valem para todos os seus lutadores.";
        _note.AddThemeColorOverride("font_color", new Color(success ? "bad3e9" : "ffab8a"));
        foreach (Node child in _cards.GetChildren())
        {
            _cards.RemoveChild(child);
            child.QueueFree();
        }
        foreach (var item in InventoryState.Catalog)
        {
            bool owned = bag.Owns(item);
            bool worn = bag.Wears(item);
            var card = new PanelContainer { CustomMinimumSize = new Vector2(288, 344) };
            card.AddThemeStyleboxOverride("panel", Box("1c304c", worn ? "58dfc2" : "324966", 20));
            _cards.AddChild(card);
            var stack = new VBoxContainer();
            stack.AddThemeConstantOverride("separation", 10);
            card.AddChild(stack);
            var state = Caption(17, worn ? "58dfc2" : "ffcd60");
            state.Text = worn ? "EQUIPADO" : owned ? "NA MOCHILA" : _shop ? $"{item.Price} Zeni" : "ESPAÇO LIVRE";
            stack.AddChild(state);
            var icon = new TextureRect
            {
                Texture = new AtlasTexture
                {
                    Atlas = GD.Load<Texture2D>("res://assets/shop/equipment.png"),
                    Region = new Rect2(item.Id * 724, 0, 724, 724), FilterClip = true
                },
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = SizeFlags.ExpandFill,
                Modulate = !_shop && !owned ? new Color(1, 1, 1, .28f) : Colors.White,
            };
            stack.AddChild(icon);
            var name = Caption(23, "ffffff");
            name.Text = item.Name;
            stack.AddChild(name);
            var bonus = Caption(19, "91d9ff");
            bonus.Text = item.Bonus;
            stack.AddChild(bonus);
            GearAction action = !owned ? GearAction.Buy : worn ? GearAction.Remove : GearAction.Equip;
            var button = new Button { Disabled = _busy || (!owned && (!_shop || bag.Zeni < item.Price)) };
            button.Text = owned ? worn ? "Retirar" : "Equipar" : !_shop ? "Na loja do Kame"
                : bag.Zeni < item.Price ? $"Faltam {item.Price - bag.Zeni} Zeni" : "Comprar";
            StyleButton(button, owned ? "146859" : "ae4b1b");
            button.Pressed += () => Request(action, item.Id);
            stack.AddChild(button);
        }
    }
}
