using Godot;

// A child of the interpolated VisualRoot, below both multiplayer spawn containers.
public partial class LaneShadow : Node2D
{
    private Node2D _visual = null!;
    private Player? _player;
    private StageEnemy? _enemy;
    private Player? _localPlayer;
    private bool _inReach;

    public override void _Ready()
    {
        _visual = GetParent<Node2D>();
        _player = _visual.GetParent() as Player;
        _enemy = _visual.GetParent() as StageEnemy;
        ZAsRelative = false;
        ZIndex = -2;
        Position = new Vector2(0, BearThiefLane.FootOffset);
        Scale = new Vector2(_enemy is null ? 32 : _enemy.IsStageBoss ? 55 : 35, 8);
        ProcessPriority = 1; // Sort after network interpolation.
        Visible = false;
    }

    public override void _Process(double delta)
    {
        bool inLane = WorldMaps.IsBearThiefArea(_player?.MapId ?? _enemy?.AreaId);
        if (!inLane)
        {
            if (Visible)
            {
                _visual.ZIndex = 0;
                Visible = false;
            }
            return;
        }

        Visible = true;
        _visual.ZIndex = Mathf.RoundToInt(GlobalPosition.Y - BearThiefLane.Back) + 1;
        if (_enemy is null)
            return;

        if (!Multiplayer.HasMultiplayerPeer())
            return;

        if (!GodotObject.IsInstanceValid(_localPlayer))
        {
            _localPlayer = null;
            foreach (Node node in GetTree().GetNodesInGroup("player"))
            {
                if (node is Player player && player.OwnerPeerId == Multiplayer.GetUniqueId())
                {
                    _localPlayer = player;
                    break;
                }
            }
        }

        bool reachable = _localPlayer is { CanAct: true } && _enemy.CanAct
            && _localPlayer.MapId == _enemy.AreaId
            && BearThiefLane.CanPunch(_enemy.GlobalPosition - _localPlayer.GlobalPosition,
                _localPlayer.FacingDirection, _localPlayer.AttackRange);
        if (_inReach != reachable)
        {
            _inReach = reachable;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 1, new Color(0.15f, 0.08f, 0.03f, 0.40f));
        if (_inReach)
        {
            DrawArc(Vector2.Zero, 1.15f, 0, Mathf.Tau, 32, new Color("633416"), 0.55f);
            DrawArc(Vector2.Zero, 1.15f, 0, Mathf.Tau, 32, new Color("ffdf55"), 0.26f);
        }
    }
}
