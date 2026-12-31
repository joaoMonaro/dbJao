using Godot;

public partial class Yamcha : StageEnemy
{
    public enum Phase { Pursuit, Warning, Recovery }

    [Export] public Phase CurrentPhase { get; private set; }
    [Export] public float TargetY { get; private set; }

    public override decimal IncomingPhysicalMultiplier =>
        CurrentPhase == Phase.Recovery ? 1.5m : 1m;

    private float _remaining;
    private Label _hint = null!;
    private Polygon2D _band = null!;

    public override void _Ready()
    {
        base._Ready();
        _hint = GetNode<Label>("VisualRoot/Hint");
        _band = GetNode<Polygon2D>("VisualRoot/Warning");
        PresentAttack();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        PresentAttack();
    }

    protected override bool AdvanceSpecialAttack(float delta)
    {
        _remaining -= delta;
        if (_remaining > 0)
            return CurrentPhase != Phase.Pursuit;

        switch (CurrentPhase)
        {
            case Phase.Pursuit:
                if (IsAttacking || FindNearestTarget() is not { } target)
                    return false;

                TargetY = target.GlobalPosition.Y;
                Velocity = Vector2.Zero;
                UpdateServerMovementState(target.GlobalPosition.X < GlobalPosition.X ? Vector2.Left : Vector2.Right);
                CurrentPhase = Phase.Warning;
                _remaining = 0.9f;
                break;
            case Phase.Warning:
                CurrentPhase = Phase.Recovery;
                _remaining = 2f;
                foreach (Node node in GetTree().GetNodesInGroup("player"))
                {
                    if (node is Player player && player.CanAct && player.MapId == AreaId
                        && Mathf.Abs(player.GlobalPosition.Y - TargetY) <= BearThiefLane.DepthTolerance)
                        TryAttack(player);
                }
                break;
            case Phase.Recovery:
                CurrentPhase = Phase.Pursuit;
                _remaining = 2.5f;
                break;
        }
        return true;
    }

    private void PresentAttack()
    {
        _band.Visible = CurrentPhase == Phase.Warning;
        if (_band.Visible)
            _band.GlobalPosition = new Vector2(WorldMaps.YamchaBossBounds.Position.X,
                TargetY + BearThiefLane.FootOffset);

        _hint.Text = CurrentPhase switch
        {
            Phase.Warning => "RAJADA DE AREIA!",
            Phase.Recovery => "VULNERÁVEL",
            _ => "YAMCHA",
        };
        _hint.Modulate = CurrentPhase == Phase.Recovery ? new Color("7fffc7") : new Color("ffce72");
    }
}
