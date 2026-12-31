using Godot;
using System.Collections.Generic;
using static HudArt;

// Only entities already visible to this client are considered. Never requests hidden positions.
public partial class DragonRadar : TextureButton
{
    private const float Radius = 49;
    private static readonly Vector2 Center = new(90, 102);
    private readonly List<Vector2> _targets = new();
    private readonly List<Vector2> _allies = new();
    private Player? _hero;
    private Vector2 _point;
    private Rect2 _bounds;
    private string _area = "";
    private string _title = "";
    private string _balance = "";
    private float _updateSeconds;
    private int _nearby;

    public override void _Ready()
    {
        TooltipText = "Abrir mapa de fases [M]";
        MouseDefaultCursorShape = CursorShape.PointingHand;
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }

    public void Bind(Player? hero)
    {
        if (IsInstanceValid(_hero))
            _hero!.InventoryReply -= OnInventoryReply;
        _targets.Clear();
        _allies.Clear();
        _hero = hero;
        _area = "";
        Visible = hero != null;
        if (hero == null)
            return;
        hero.InventoryReply += OnInventoryReply;
        UpdateZone();
        OnInventoryReply(0, "", true);
    }

    private void OnInventoryReply(int action, string message, bool success)
    {
        if (_hero == null)
            return;
        _balance = $"{_hero.Inventory.Zeni:N0} Zeni";
        QueueRedraw();
    }

    internal static string Location(string map) => map switch
    {
        WorldMaps.KameHouse => "Ilha Kame",
        WorldMaps.CleanPath => "Caminho Limpo",
        WorldMaps.BearThief01 => "Bear Thief  ·  01",
        WorldMaps.BearThief02 => "Bear Thief  ·  02",
        WorldMaps.BearThief03 => "Bear Thief  ·  03",
        WorldMaps.BearThiefBoss => "Bear Thief  ·  Chefe",
        WorldMaps.Oolong01 => "Campos de Oolong",
        WorldMaps.Yamcha01 => "Dunas do deserto",
        WorldMaps.Oolong02 => "Vila de Oolong",
        WorldMaps.Yamcha02 => "Cânion dos lobos",
        WorldMaps.OolongBoss => "Oolong  ·  Chefe",
        WorldMaps.YamchaBoss => "Yamcha  ·  Chefe",
        _ => "Mundo"
    };

    public void UpdateZone()
    {
        if (_hero == null || _hero.MapId == _area)
            return;
        _area = _hero.MapId;
        _title = Location(_area);
        WorldMaps.TryGetBounds(_area, out _bounds);
        _updateSeconds = 0;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!Visible || !IsInstanceValid(_hero))
            return;
        _updateSeconds -= (float)delta;
        if (_updateSeconds > 0)
            return;
        _updateSeconds = .12f;
        var position = Marker(_hero!.GlobalPosition);
        _allies.Clear();
        _targets.Clear();
        foreach (var npc in GetTree().GetNodesInGroup("npc"))
            if (npc is NpcBase { CanAct: true } target && target.AreaId == _area)
                _targets.Add(Marker(target.GlobalPosition));
        foreach (var node in GetTree().GetNodesInGroup("player"))
            if (node is Player other && other != _hero && other.MapId == _area)
                _allies.Add(Marker(other.GlobalPosition));
        if (_area == WorldMaps.KameHouse && GetTree().CurrentScene is { } island)
        {
            if (island.GetNodeOrNull<Node2D>("Bulma") is { } bulma)
                _allies.Add(Marker(bulma.GlobalPosition));
            if (island.GetNodeOrNull<Node2D>("MasterKame") is { } kame)
                _allies.Add(Marker(kame.GlobalPosition));
        }
        if (_point != position || _targets.Count != 0 || _allies.Count != 0 || _nearby > 0)
            QueueRedraw();
        _point = position;
        _nearby = _targets.Count + _allies.Count;
    }

    private Vector2 Marker(Vector2 point)
    {
        if (!_bounds.HasArea())
            return Center;
        Vector2 fraction = (point - _bounds.GetCenter()) / _bounds.Size;
        return Center + (fraction * (Radius * 1.87f)).LimitLength(Radius - 4);
    }

    public override void _Draw()
    {
        Slash(this, -230, 44, 301, 49, 33, Ink);
        Slash(this, -220, 48, 275, 41, 27, Orange);
        Slash(this, -211, 52, 271, 33, 21, Ink);
        Slash(this, -175, 91, 241, 43, 31, Ink);
        Slash(this, -167, 127, 213, 4, 7, Orange);
        Slash(this, -246, 48, 127, 5, 24, Gold);
        Slash(this, -256, 55, 79, 3, 21, Ink);
        Caption(this, _title, -189, 78, _title.Length > 14 ? 21 : 26, Paper, 214, HorizontalAlignment.Center);
        Stamp(this, Coins, new Rect2(-142, 87, 52, 43));
        Caption(this, _balance, -86, 117, 21, Gold, 115);
        DrawCircle(Center, 74, new Color(0,0,0,.33f));
        Stamp(this, Scope, new Rect2(0, 4, 182, 182), IsHovered() ? new Color(1.22f,1.2f,1.16f) : Colors.White);
        foreach (var pos in _targets)
            Dot(pos, new Color("ff5634"), 4);
        foreach (var pos in _allies)
            Dot(pos, new Color("72ffff"), 4);
        Dot(_point, new Color("fff755"), 6);
    }

    private void Dot(Vector2 pos, Color tint, float radius)
    {
        DrawCircle(pos, radius + 1.7f, Ink);
        DrawCircle(pos, radius, tint);
        DrawCircle(pos-Vector2.One, 1.8f, Colors.White);
    }
}
