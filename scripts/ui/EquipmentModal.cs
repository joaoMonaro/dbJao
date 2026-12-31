using Godot;
using System;
using static HudArt;

public partial class EquipmentModal : ColorRect
{
    private const float RequestTimeoutSeconds = 6.0f;

    private Player? _hero;
    private bool _shop;
    private bool _busy;
    private float _busyElapsed;
    private Guid? _selectedItemId;

    private readonly Label _title = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Label _capacity = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Label _wallet = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Label _note = new() { VerticalAlignment = VerticalAlignment.Center };
    private TextureRect _symbol = null!;

    private readonly HBoxContainer _shopView = new();
    private readonly PanelContainer _merchant = new()
    {
        ClipContents = true,
        CustomMinimumSize = new Vector2(240, 382),
    };
    private readonly HBoxContainer _cards = new();

    private readonly HBoxContainer _bagView = new();
    private readonly VBoxContainer _equippedColumn = new();
    private readonly GridContainer _bagGrid = new() { Columns = 5 };
    private readonly PanelContainer _detailsPanel = new()
    {
        CustomMinimumSize = new Vector2(280, 382),
    };
    private readonly VBoxContainer _detailsContent = new();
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
        ModalArt.Frame(panel, 22);
        center.AddChild(panel);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 18);
        panel.AddChild(content);

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 18);
        content.AddChild(header);
        _symbol = ModalArt.Heading(header, Icon(Bag));
        ModalArt.Text(_title, Paper, 34);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_title);
        ModalArt.Text(_capacity, ModalArt.Blue, 20);
        header.AddChild(_capacity);
        ModalArt.Text(_wallet, Gold, 24);
        header.AddChild(_wallet);
        var close = new Button { Text = "Fechar   [Esc]" };
        ModalArt.ButtonStyle(close, true);
        close.Pressed += Close;
        header.AddChild(close);

        // Shop view (Master Kame)
        content.AddChild(_shopView);
        _shopView.AddThemeConstantOverride("separation", 14);
        _shopView.AddChild(_merchant);
        _merchant.AddThemeStyleboxOverride("panel", ModalArt.Box(Ink, Ink, 5));
        var island = GD.Load<Texture2D>("res://assets/maps/kame_house.png");
        var kame = GD.Load<Texture2D>("res://assets/shop/kame.png");
        _merchant.Draw += () => DrawKame(island, kame);
        _shopView.AddChild(_cards);
        _cards.AddThemeConstantOverride("separation", 12);

        // Bag view (4 equipped slots + 5x4 bag grid + details/actions panel)
        content.AddChild(_bagView);
        _bagView.AddThemeConstantOverride("separation", 18);
        _equippedColumn.AddThemeConstantOverride("separation", 10);
        _equippedColumn.CustomMinimumSize = new Vector2(180, 0);
        _bagView.AddChild(_equippedColumn);

        var gridWrap = new VBoxContainer();
        gridWrap.AddThemeConstantOverride("separation", 8);
        var gridTitle = new Label { Text = "MOCHILA (20 SLOTS)" };
        ModalArt.Text(gridTitle, Gold, 16);
        gridWrap.AddChild(gridTitle);
        _bagGrid.AddThemeConstantOverride("h_separation", 8);
        _bagGrid.AddThemeConstantOverride("v_separation", 8);
        gridWrap.AddChild(_bagGrid);
        _bagView.AddChild(gridWrap);

        _detailsPanel.AddThemeStyleboxOverride("panel", ModalArt.Box(new Color("0d1931"), new Color("385780"), 14, 3));
        _detailsContent.AddThemeConstantOverride("separation", 12);
        _detailsPanel.AddChild(_detailsContent);
        _bagView.AddChild(_detailsPanel);

        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 16);
        content.AddChild(footer);
        ModalArt.Text(_note, new Color("bad3e9"), 18);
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
        _merchant.DrawTextureRect(kame, new Rect2((size.X - 300) / 2, size.Y - 310, 300, 300), false);
    }

    public void Bind(Player? hero)
    {
        if (IsInstanceValid(_hero))
        {
            Close();
            _hero!.InventoryReply -= OnReply;
        }
        _hero = hero;
        _selectedItemId = null;
        if (hero != null)
            hero.InventoryReply += OnReply;
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_hero) || !_hero!.IsInsideTree())
            return;
        if (_busy)
        {
            _busyElapsed += (float)delta;
            if (_busyElapsed >= RequestTimeoutSeconds)
            {
                _busy = false;
                _busyElapsed = 0;
                if (Visible)
                    Render("Tempo esgotado aguardando o servidor.", false);
            }
        }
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
            {
                Close();
                return true;
            }
            if (!Visible && key.Keycode == Key.B)
            {
                Open(false);
                return true;
            }
            if (!Visible && key.Keycode == Key.E)
            {
                if (_hero!.NearKame)
                {
                    Open(true);
                    return true;
                }
                if (_hero.CanTalkTo("Bulma"))
                    return false;
                WorldItem? nearby = FindNearestWorldItem();
                if (nearby is not null)
                {
                    _hero.SendPickupRequest(nearby.ItemInstanceId);
                    return true;
                }
            }
            return Visible;
        }
        if (!Visible && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            if (_hero!.NearKame && GetTree().CurrentScene.GetNodeOrNull<Node2D>("MasterKame") is { } npc
                && new Rect2(-52, -143, 104, 213).HasPoint(npc.GetLocalMousePosition()))
            {
                Open(true);
                return true;
            }
            WorldItem? clicked = FindClickedWorldItem();
            if (clicked is not null)
            {
                _hero.SendPickupRequest(clicked.ItemInstanceId);
                return true;
            }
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
        _shopView.Visible = shop;
        _bagView.Visible = !shop;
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
        _busyElapsed = 0;
    }

    private void Request(GearAction action, string targetId = "")
    {
        if (_busy || _hero is null)
            return;
        _busy = true;
        _busyElapsed = 0;
        if (action is GearAction.Talk or GearAction.OpenBag)
        {
            _wallet.Text = "…";
            _capacity.Text = "";
            _shopView.Hide();
            _bagView.Hide();
            _switch.Hide();
            _note.Text = _shop ? "Consultando a loja…" : "Consultando a mochila…";
        }
        else
        {
            Render("Aguarde…", true);
        }
        _hero.SendGearRequest(action, targetId);
    }

    private void OnReply(int action, string message, bool success)
    {
        if (action >= 0)
        {
            _busy = false;
            _busyElapsed = 0;
        }
        if (Visible && !_busy)
        {
            _shopView.Visible = _shop;
            _bagView.Visible = !_shop;
            Render(message, success);
        }
    }

    private void Render(string message, bool success)
    {
        InventoryState bag = _hero!.Inventory;
        _wallet.Text = $"{bag.Zeni:N0} Zeni";
        _capacity.Text = $"{bag.BagUsedCount}/{InventoryState.BagCapacity}";
        _switch.Visible = _hero.NearKame;
        _switch.Disabled = _busy;
        _switch.Text = _shop ? "Mochila" : "Loja do Kame";
        _note.Text = message.Length > 0 ? message : _shop
            ? "Compre peças independentes ou derrote inimigos para obter drops."
            : "Selecione um item para equipar, desequipar ou dropar no chão.";
        _note.AddThemeColorOverride("font_color", new Color(success ? "bad3e9" : "ffab8a"));

        if (_selectedItemId is { } selectedId && bag.FindItem(selectedId) is null)
            _selectedItemId = null;

        if (_shop)
            RenderShop(bag);
        else
            RenderBag(bag);
    }

    private void RenderShop(InventoryState bag)
    {
        Clear(_cards);
        bool hasSpace = bag.FindFirstFreeBagSlot() >= 0;
        foreach (var item in ItemRegistry.ShopCatalog)
        {
            int price = item.ShopPrice ?? 0;
            bool affordable = bag.Zeni >= price;
            bool available = affordable && hasSpace;
            Color edge = available ? Orange : new Color("385780");
            var card = new PanelContainer { CustomMinimumSize = new Vector2(228, 382) };
            card.AddThemeStyleboxOverride("panel", ModalArt.Box(new Color("0d1931"), edge, 14, 4));
            _cards.AddChild(card);

            var stack = new VBoxContainer();
            stack.AddThemeConstantOverride("separation", 8);
            card.AddChild(stack);

            var priceRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            stack.AddChild(priceRow);
            priceRow.AddChild(new TextureRect
            {
                Texture = Icon(Coins),
                CustomMinimumSize = new Vector2(34, 28),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            });
            var priceLabel = new Label { Text = $"{price} Zeni" };
            ModalArt.Text(priceLabel, affordable ? Gold : Paper, 20);
            priceRow.AddChild(priceLabel);

            var display = new Control { SizeFlagsVertical = SizeFlags.ExpandFill };
            ModalArt.Showcase(display, available);
            stack.AddChild(display);
            var icon = new TextureRect
            {
                Texture = WorldItem.LoadItemIcon(item),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Modulate = item.IconTile < 0 ? new Color(item.AccentHex) : Colors.White,
            };
            display.AddChild(icon);
            icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

            var name = new Label { Text = item.Name, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            ModalArt.Text(name, Colors.White, 18);
            stack.AddChild(name);

            var slot = new Label { Text = item.SlotDisplayName.ToUpperInvariant(), HorizontalAlignment = HorizontalAlignment.Center };
            ModalArt.Text(slot, new Color("8fb2d9"), 13);
            stack.AddChild(slot);

            var bonus = new Label { Text = item.Bonus, HorizontalAlignment = HorizontalAlignment.Center };
            ModalArt.Text(bonus, ModalArt.Blue, 16);
            stack.AddChild(bonus);

            var button = new Button
            {
                Disabled = _busy || !available,
                Text = !hasSpace ? "Mochila cheia" : !affordable ? $"Faltam {price - bag.Zeni}" : "Comprar",
            };
            ModalArt.ButtonStyle(button, false);
            button.Pressed += () => Request(GearAction.Buy, item.Id);
            stack.AddChild(button);
        }
    }

    private void RenderBag(InventoryState bag)
    {
        Clear(_equippedColumn);
        var equipTitle = new Label { Text = "EQUIPADOS" };
        ModalArt.Text(equipTitle, Gold, 16);
        _equippedColumn.AddChild(equipTitle);

        foreach (EquipSlot slot in ItemRegistry.EquipSlotOrder)
        {
            ItemInstance? equipped = bag.GetEquippedItem(slot);
            _equippedColumn.AddChild(BuildSlotButton(slot, equipped, isSelected: equipped?.Id == _selectedItemId));
        }

        Clear(_bagGrid);
        for (int i = 0; i < InventoryState.BagCapacity; i++)
        {
            ItemInstance? item = bag.GetBagItem(i);
            _bagGrid.AddChild(BuildBagSlotButton(i, item, isSelected: item?.Id == _selectedItemId));
        }

        RenderDetails(bag);
    }

    private Button BuildSlotButton(EquipSlot slot, ItemInstance? instance, bool isSelected)
    {
        ItemDefinition? def = instance is not null && ItemRegistry.TryGet(instance.DefinitionId, out var found) ? found : null;
        Color edge = isSelected ? Colors.White : def is not null ? Gold : new Color("385780");
        Color fill = def is not null ? new Color("372237") : new Color("0b152a");
        var button = new Button
        {
            CustomMinimumSize = new Vector2(180, 78),
            Name = $"EquipSlot_{ItemRegistry.ToSlotKey(slot)}",
        };
        StyleSlotButton(button, fill, edge);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        button.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 8);

        if (def is not null)
        {
            row.AddChild(new TextureRect
            {
                Texture = WorldItem.LoadItemIcon(def),
                CustomMinimumSize = new Vector2(44, 44),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Modulate = def.IconTile < 0 ? new Color(def.AccentHex) : Colors.White,
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        var slotLabel = new Label { Text = ItemRegistry.SlotLabel(slot).ToUpperInvariant(), MouseFilter = MouseFilterEnum.Ignore };
        ModalArt.Text(slotLabel, def is not null ? Gold : new Color("7087a5"), 12);
        var nameLabel = new Label
        {
            Text = def?.Name ?? "Vazio",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        ModalArt.Text(nameLabel, def is not null ? Colors.White : new Color("657b98"), 13);
        text.AddChild(slotLabel);
        text.AddChild(nameLabel);
        row.AddChild(text);

        if (instance is not null)
        {
            Guid selected = instance.Id;
            button.Pressed += () =>
            {
                _selectedItemId = selected;
                Render(string.Empty, true);
            };
        }
        else
        {
            button.Disabled = true;
        }
        return button;
    }

    private Button BuildBagSlotButton(int index, ItemInstance? instance, bool isSelected)
    {
        ItemDefinition? def = instance is not null && ItemRegistry.TryGet(instance.DefinitionId, out var found) ? found : null;
        Color edge = isSelected ? Colors.White : def is not null ? Orange : new Color("2a4263");
        Color fill = def is not null ? new Color("102140") : new Color("081122");
        var button = new Button
        {
            CustomMinimumSize = new Vector2(82, 82),
            Name = $"BagSlot_{index}",
            TooltipText = def is not null ? $"{def.Name} ({def.Bonus})" : "Espaço vazio",
        };
        StyleSlotButton(button, fill, edge);

        if (def is not null && instance is not null)
        {
            var stack = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            button.AddChild(stack);
            stack.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 6);
            stack.AddChild(new TextureRect
            {
                Texture = WorldItem.LoadItemIcon(def),
                CustomMinimumSize = new Vector2(46, 46),
                SizeFlagsVertical = SizeFlags.ExpandFill,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Modulate = def.IconTile < 0 ? new Color(def.AccentHex) : Colors.White,
                MouseFilter = MouseFilterEnum.Ignore,
            });
            var badge = new Label
            {
                Text = $"+{def.Percent}%",
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            ModalArt.Text(badge, new Color(def.AccentHex), 12);
            stack.AddChild(badge);

            Guid selected = instance.Id;
            button.Pressed += () =>
            {
                _selectedItemId = selected;
                Render(string.Empty, true);
            };
        }
        else
        {
            button.Disabled = true;
        }
        return button;
    }

    private void RenderDetails(InventoryState bag)
    {
        Clear(_detailsContent);
        ItemInstance? selected = _selectedItemId is { } id ? bag.FindItem(id) : null;
        if (selected is null || !ItemRegistry.TryGet(selected.DefinitionId, out var def))
        {
            var empty = new Label
            {
                Text = "Nenhum item selecionado.\n\nClique em um equipamento na mochila ou em um slot equipado para ver os detalhes e ações.",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                SizeFlagsVertical = SizeFlags.ExpandFill,
            };
            ModalArt.Text(empty, new Color("8fb2d9"), 16);
            _detailsContent.AddChild(empty);
            return;
        }

        var badge = new Label
        {
            Text = selected.IsEquipped ? $"EQUIPADO  •  {def.SlotDisplayName.ToUpperInvariant()}" : $"NA MOCHILA  •  {def.SlotDisplayName.ToUpperInvariant()}",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        ModalArt.Text(badge, selected.IsEquipped ? Gold : ModalArt.Blue, 13);
        _detailsContent.AddChild(badge);

        var display = new Control { CustomMinimumSize = new Vector2(0, 120) };
        ModalArt.Showcase(display, selected.IsEquipped);
        _detailsContent.AddChild(display);
        var icon = new TextureRect
        {
            Texture = WorldItem.LoadItemIcon(def),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Modulate = def.IconTile < 0 ? new Color(def.AccentHex) : Colors.White,
        };
        display.AddChild(icon);
        icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var name = new Label { Text = def.Name, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        ModalArt.Text(name, Colors.White, 22);
        _detailsContent.AddChild(name);

        var bonus = new Label { Text = def.Bonus, HorizontalAlignment = HorizontalAlignment.Center };
        ModalArt.Text(bonus, new Color("67e6c9"), 18);
        _detailsContent.AddChild(bonus);

        var desc = new Label { Text = def.Description, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsVertical = SizeFlags.ExpandFill };
        ModalArt.Text(desc, new Color("bad3e9"), 14);
        _detailsContent.AddChild(desc);

        string instanceKey = selected.Id.ToString("N");
        var primaryButton = new Button { Disabled = _busy };
        if (selected.IsEquipped)
        {
            primaryButton.Text = "Desequipar";
            ModalArt.ButtonStyle(primaryButton, true);
            primaryButton.Pressed += () => Request(GearAction.Remove, instanceKey);
        }
        else
        {
            bool slotOccupied = def.Slot is { } eqSlot && bag.GetEquippedItem(eqSlot) is not null;
            primaryButton.Text = slotOccupied ? "Trocar equipamento" : "Equipar";
            ModalArt.ButtonStyle(primaryButton, false);
            primaryButton.Pressed += () => Request(GearAction.Equip, instanceKey);
        }
        _detailsContent.AddChild(primaryButton);

        var dropButton = new Button
        {
            Text = "Dropar no chão",
            Disabled = _busy || !def.IsDroppable,
        };
        ModalArt.ButtonStyle(dropButton, true);
        dropButton.Pressed += () => Request(GearAction.Drop, instanceKey);
        _detailsContent.AddChild(dropButton);
    }

    private WorldItem? FindNearestWorldItem()
    {
        if (_hero is null)
            return null;
        WorldItem? best = null;
        float bestDistSq = WorldItem.PickupDistance * WorldItem.PickupDistance;
        foreach (Node node in GetTree().GetNodesInGroup("world_item"))
        {
            if (node is not WorldItem item || !item.Visible || item.AreaId != _hero.MapId || item.IsClaimed)
                continue;
            float distSq = _hero.GlobalPosition.DistanceSquaredTo(item.GlobalPosition);
            if (distSq <= bestDistSq)
            {
                best = item;
                bestDistSq = distSq;
            }
        }
        return best;
    }

    private WorldItem? FindClickedWorldItem()
    {
        if (_hero is null)
            return null;
        var hitBox = new Rect2(-32, -54, 64, 68);
        foreach (Node node in GetTree().GetNodesInGroup("world_item"))
        {
            if (node is not WorldItem item || !item.Visible || item.AreaId != _hero.MapId || item.IsClaimed)
                continue;
            if (_hero.GlobalPosition.DistanceSquaredTo(item.GlobalPosition) > WorldItem.PickupDistance * WorldItem.PickupDistance)
                continue;
            if (hitBox.HasPoint(item.GetLocalMousePosition()))
                return item;
        }
        return null;
    }

    private static void StyleSlotButton(Button button, Color fill, Color edge)
    {
        button.AddThemeStyleboxOverride("normal", ModalArt.Box(fill, edge, 6, 3));
        button.AddThemeStyleboxOverride("hover", ModalArt.Box(fill.Lightened(0.14f), Colors.White, 6, 3));
        button.AddThemeStyleboxOverride("pressed", ModalArt.Box(fill.Darkened(0.12f), Gold, 6, 3));
        button.AddThemeStyleboxOverride("disabled", ModalArt.Box(fill, edge, 6, 2));
    }

    private static void Clear(Node container)
    {
        foreach (Node child in container.GetChildren())
        {
            container.RemoveChild(child);
            child.QueueFree();
        }
    }
}
