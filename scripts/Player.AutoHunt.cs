using Godot;

public partial class Player
{
    [Signal] public delegate void AutoHuntChangedEventHandler();

    [Export]
    public bool IsAutoHunting
    {
        get => _autoHunting;
        private set
        {
            if (_autoHunting == value)
                return;

            // Rooms 02/03 resolve the hit immediately. Release the recovery on
            // manual takeover, but leave the server's attack cooldown untouched.
            if (!value && NetworkManager.RunningAsServer && !InLane && IsAttacking)
                IsAttacking = false;
            _autoHunting = value;
            _huntTarget = null;
            _huntSearchRemaining = 0;
            EmitSignal(SignalName.AutoHuntChanged);
        }
    }

    public bool IsWolfRoom => MapId is WorldMaps.BearThief01
        or WorldMaps.BearThief02 or WorldMaps.BearThief03;

    private bool _autoHunting;
    private StageEnemy? _huntTarget;
    private float _huntSearchRemaining;

    public override void _Input(InputEvent input)
    {
        // A brief tap can start and end between two physics frames. Send the stop
        // reliably even if the regular movement packet is lost.
        if (!IsAutoHunting || NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId()
            || GetViewport().GuiGetFocusOwner() is LineEdit)
            return;

        if (input.IsActionPressed("move_left") || input.IsActionPressed("move_right")
            || input.IsActionPressed("move_up") || input.IsActionPressed("move_down"))
            RpcId(NetworkConstants.ServerPeerId, MethodName.RequestAutoHunt, false);
    }

    public void ToggleAutoHunt()
    {
        if (NetworkManager.RunningAsServer || OwnerPeerId != Multiplayer.GetUniqueId()
            || !IsWolfRoom || !CanAct)
            return;

        RpcId(NetworkConstants.ServerPeerId, MethodName.RequestAutoHunt, !IsAutoHunting);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false,
        TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestAutoHunt(bool enabled)
    {
        if (TryValidateSender(out _, "caça automática"))
            SetServerAutoHunt(enabled);
    }

    internal void SetServerAutoHunt(bool enabled)
    {
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer())
            return;

        if (enabled && (!IsWolfRoom || !CanAct || _serverInputDirection != Vector2.Zero))
            return;

        IsAutoHunting = enabled;
    }

    private bool IsHuntTarget(StageEnemy? enemy) =>
        enemy is not null && GodotObject.IsInstanceValid(enemy) && !enemy.IsQueuedForDeletion()
        && enemy.AreaId == MapId && enemy.EnemyId == EnemyRegistry.WolfId
        && !enemy.IsStageBoss && enemy.CanAct;

    private StageEnemy? FindHuntTarget()
    {
        StageEnemy? nearest = null;
        float bestDistance = float.PositiveInfinity;
        foreach (Node node in GetTree().GetNodesInGroup("npc"))
        {
            if (node is not StageEnemy enemy || !IsHuntTarget(enemy))
                continue;

            float distance = GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition);
            if (distance < bestDistance)
            {
                nearest = enemy;
                bestDistance = distance;
            }
        }
        return nearest;
    }

    private Vector2 GetHuntDirection(float delta)
    {
        if (!IsHuntTarget(_huntTarget))
        {
            _huntSearchRemaining -= delta;
            if (_huntSearchRemaining > 0)
                return Vector2.Zero;

            _huntTarget = FindHuntTarget();
            _huntSearchRemaining = _huntTarget is null ? 0.25f : 0;
            if (_huntTarget is null)
                return Vector2.Zero;
        }

        Vector2 offset = _huntTarget!.GlobalPosition - GlobalPosition;
        Vector2 facing = offset.X < 0 ? Vector2.Left : Vector2.Right;
        if (CanReachWithPunch(offset, facing))
        {
            FacingDirection = facing;
            if (_attackCooldownRemaining <= 0)
                TryStartBasicAttack(OwnerPeerId);
            return Vector2.Zero;
        }

        // Approach from the side when chasing across rows. Otherwise the two
        // bodies can meet vertically before a horizontal punch can connect.
        float sideGap = AttackRange * 0.7f;
        if (Mathf.Abs(offset.X) < sideGap)
        {
            float side = offset.X < 0 ? -1 : 1;
            if (Mathf.Abs(offset.X) < 1)
                side = GlobalPosition.X < GetMapBounds().GetCenter().X ? -1 : 1;
            offset.X -= side * sideGap;
        }
        return offset.Normalized();
    }
}
