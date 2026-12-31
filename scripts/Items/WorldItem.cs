using Godot;
using System;

public partial class WorldItem : Node2D
{
    public const float PickupDistance = 90.0f;
    public const float DefaultLifetimeSeconds = 120.0f;

    [Export] public string AreaId { get; set; } = string.Empty;
    [Export] public string DefinitionId { get; set; } = string.Empty;
    [Export] public int Quantity { get; set; } = 1;
    [Export] public float LifetimeSeconds { get; set; } = DefaultLifetimeSeconds;

    public Guid ItemInstanceId
    {
        get
        {
            if (_itemInstanceId != Guid.Empty)
                return _itemInstanceId;
            if (Guid.TryParse(Name, out Guid parsed))
                _itemInstanceId = parsed;
            return _itemInstanceId;
        }
        set
        {
            _itemInstanceId = value;
            if (value != Guid.Empty)
                Name = value.ToString("N");
        }
    }

    public bool IsClaimed => _claimed;

    private Guid _itemInstanceId;
    private float _remainingLifetime;
    private bool _claimed;
    private Label? _label;
    private TextureRect? _icon;
    private string _renderedDefinitionId = string.Empty;
    private float _pulseTime;

    public override void _Ready()
    {
        AddToGroup("world_item");
        _remainingLifetime = Mathf.Max(LifetimeSeconds, 1.0f);
        if (NetworkManager.RunningAsServer)
            return;

        _icon = new TextureRect
        {
            Position = new Vector2(-24, -46),
            Size = new Vector2(48, 48),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(_icon);

        _label = new Label
        {
            Position = new Vector2(-120, -76),
            Size = new Vector2(240, 26),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _label.AddThemeFontOverride("font", HudArt.Bold);
        _label.AddThemeFontSizeOverride("font_size", 15);
        _label.AddThemeColorOverride("font_outline_color", HudArt.Ink);
        _label.AddThemeConstantOverride("outline_size", 5);
        AddChild(_label);
        RefreshVisual();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (NetworkManager.RunningAsServer)
        {
            if (_claimed)
                return;
            _remainingLifetime -= dt;
            if (_remainingLifetime <= 0.0f)
                QueueFree();
            return;
        }

        RefreshVisual();
        Player? localPlayer = FindLocalPlayer();
        bool sameArea = localPlayer is not null && localPlayer.MapId == AreaId;
        Visible = sameArea;
        if (!sameArea)
            return;

        _pulseTime += dt;
        float bob = Mathf.Sin(_pulseTime * 4.0f) * 3.0f;
        if (_icon is not null)
            _icon.Position = new Vector2(-24, -46 + bob);
        if (_label is not null)
        {
            bool inRange = localPlayer!.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= PickupDistance * PickupDistance;
            string name = ItemRegistry.TryGet(DefinitionId, out var def) ? def.Name : DefinitionId;
            _label.Text = inRange ? $"[E] {name}" : name;
            _label.AddThemeColorOverride("font_color", inRange ? HudArt.Gold : HudArt.Paper);
            _label.Position = new Vector2(-120, -76 + bob);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (NetworkManager.RunningAsServer)
            return;

        Color accent = ItemRegistry.TryGet(DefinitionId, out var def)
            ? new Color(def.AccentHex)
            : HudArt.Gold;
        float glow = 0.24f + 0.12f * Mathf.Sin(_pulseTime * 4.0f);
        DrawCircle(new Vector2(0, -6), 24, new Color(accent, glow));
        DrawCircle(new Vector2(0, -6), 14, new Color(0, 0, 0, 0.42f));
        DrawArc(new Vector2(0, -6), 21, 0, Mathf.Tau, 24, new Color(accent, 0.85f), 2.5f);
    }

    public bool TryBeginClaim()
    {
        if (_claimed)
            return false;
        _claimed = true;
        return true;
    }

    public void CancelClaim()
    {
        _claimed = false;
    }

    public void CompleteClaim()
    {
        _claimed = true;
        QueueFree();
    }

    public static Texture2D LoadItemIcon(ItemDefinition definition)
    {
        if (definition.IconTile >= 0)
        {
            return new AtlasTexture
            {
                Atlas = GD.Load<Texture2D>("res://assets/shop/equipment.png"),
                Region = new Rect2(definition.IconTile * 724, 0, 724, 724),
                FilterClip = true,
            };
        }
        return HudArt.Icon(HudArt.Sphere);
    }

    private void RefreshVisual()
    {
        if (_icon is null || _renderedDefinitionId == DefinitionId)
            return;
        _renderedDefinitionId = DefinitionId;
        if (!ItemRegistry.TryGet(DefinitionId, out var definition))
            return;
        _icon.Texture = LoadItemIcon(definition);
        _icon.Modulate = definition.IconTile < 0 ? new Color(definition.AccentHex) : Colors.White;
    }

    private Player? FindLocalPlayer()
    {
        int localId = Multiplayer.HasMultiplayerPeer() ? Multiplayer.GetUniqueId() : 0;
        if (localId <= 0)
            return null;
        foreach (Node node in GetTree().GetNodesInGroup("player"))
        {
            if (node is Player player && player.OwnerPeerId == localId)
                return player;
        }
        return null;
    }
}
