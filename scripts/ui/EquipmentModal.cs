using Godot;
using static HudArt;

public partial class EquipmentModal : ColorRect
{
    private Player? _hero;
    private bool _shop;
    private bool _busy;
    private readonly Label _title = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Label _wallet = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Label _note = new() { VerticalAlignment = VerticalAlignment.Center };
    private TextureRect _symbol = null!;
    private readonly HBoxContainer _stock = new();
    private readonly PanelContainer _merchant = new()
    {
        ClipContents = true, CustomMinimumSize = new Vector2(270, 382)
    };
    private readonly HBoxContainer _cards = new();
    private readonly Button _switch = new();

    public override void _Ready()
    {
        Hide();
        Color = new Color("040a19af");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = new Theme { DefaultFont = Bold };
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer();
        ModalArt.Frame(panel, 25);
        center.AddChild(panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 27);
        panel.AddChild(content);
        var header = new HBoxContainer();
        content.AddChild(header);
        _symbol = ModalArt.Heading(header, Icon(Bag));
        ModalArt.Text(_title, Paper, 36);
        ModalArt.Text(_wallet, Gold, 24);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_title);
        header.AddChild(_wallet);
        var close = new Button { Text = "Fechar   [Esc]" };
        ModalArt.ButtonStyle(close, true);
        close.Pressed += Close;
        header.AddChild(close);

        content.AddChild(_stock);
        _stock.AddThemeConstantOverride("separation", 16);
        _stock.AddChild(_merchant);
        _merchant.AddThemeStyleboxOverride("panel", ModalArt.Box(Ink, Ink, 5));
        var island = GD.Load<Texture2D>("res://assets/maps/kame_house.png");
        var kame = GD.Load<Texture2D>("res://assets/shop/kame.png");
        _merchant.Draw += () => DrawKame(island, kame);
        _stock.AddChild(_cards);
        _cards.AddThemeConstantOverride("separation", 16);
        var footer = new HBoxContainer();
        content.AddChild(footer);
        ModalArt.Text(_note, new Color("bad3e9"), 19);
        _note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _note.CustomMinimumSize = new Vector2(560, 0);
        footer.AddChild(_note);
        ModalArt.ButtonStyle(_switch, true);
        _switch.Pressed += () => Open(!_shop);
        footer.AddChild(_switch);
    }

    private void DrawKame(Texture2D island, Texture2D kame)
    {
        Vector2 size = _merchant.Size;
        var area = new Rect2(5, 5, size.X - 10, size.Y - 10);
        float width = island.GetHeight() * area.Size.Aspect();
        _merchant.DrawTextureRectRegion(island, area,
            new Rect2((island.GetWidth() - width) / 2, 0, width, island.GetHeight()));
        _merchant.DrawTextureRect(kame, new Rect2((size.X - 330) / 2, size.Y - 335, 330, 330), false);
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
        _title.Text = shop ? "Loja do Mestre Kame" : "Mochila";
        _symbol.Texture = Icon(shop ? Coins : Bag);
        _merchant.Visible = shop;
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
            _stock.Hide();
            _switch.Hide();
            _note.Text = _shop ? "Consultando a loja…" : "Consultando a mochila…";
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
            _stock.Show();
            Render(message, success);
        }
    }

    private void Render(string message, bool success)
    {
        InventoryState bag = _hero!.Inventory;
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
            bool forSale = _shop && !owned;
            bool affordable = bag.Zeni >= item.Price;
            bool available = forSale && affordable;
            Color edge = worn ? Gold : available ? Orange : new Color("385780");
            var card = new PanelContainer { CustomMinimumSize = new Vector2(308, 382) };
            Color background = worn ? new Color("372237") : new Color("0d1931");
            card.AddThemeStyleboxOverride("panel", ModalArt.Box(background, edge, 20, 4));
            _cards.AddChild(card);
            var stack = new VBoxContainer();
            stack.AddThemeConstantOverride("separation", 10);
            card.AddChild(stack);
            var state = new Label();
            ModalArt.Text(state, worn ? Gold : owned ? ModalArt.Blue : Paper, 18);
            state.HorizontalAlignment = HorizontalAlignment.Center;
            state.Text = worn ? "EQUIPADO" : owned ? "NA MOCHILA" : _shop ? $"{item.Price} Zeni" : "ESPAÇO LIVRE";
            if (forSale)
            {
                var price = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
                stack.AddChild(price);
                price.AddChild(new TextureRect
                {
                    Texture = Icon(Coins), CustomMinimumSize = new Vector2(42, 34),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
                });
                ModalArt.Text(state, affordable ? Gold : Paper, 22);
                price.AddChild(state);
            }
            else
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
                Modulate = !_shop && !owned ? new Color(.93f, .94f, 1, .9f) : Colors.White,
            };
            var display = new Control { SizeFlagsVertical = SizeFlags.ExpandFill };
            ModalArt.Showcase(display, worn || available);
            stack.AddChild(display);
            display.AddChild(icon);
            icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var name = new Label();
            ModalArt.Text(name, Colors.White, 24);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.Text = item.Name;
            stack.AddChild(name);
            var bonus = new Label();
            ModalArt.Text(bonus, ModalArt.Blue, 20);
            bonus.HorizontalAlignment = HorizontalAlignment.Center;
            bonus.Text = item.Bonus;
            stack.AddChild(bonus);
            GearAction action = !owned ? GearAction.Buy : worn ? GearAction.Remove : GearAction.Equip;
            var button = new Button { Disabled = _busy || (!owned && !available) };
            button.Text = owned ? worn ? "Retirar" : "Equipar" : !_shop ? "Na loja do Kame"
                : !affordable ? $"Faltam {item.Price - bag.Zeni} Zeni" : "Comprar";
            ModalArt.ButtonStyle(button, worn);
            button.Pressed += () => Request(action, item.Id);
            stack.AddChild(button);
        }
    }
}
