using Godot;
using System.Collections.Generic;

public partial class Oolong : StageEnemy
{
    public enum Form { Normal, Warning, Charging, Exhausted }

    private const float ContactRadius = 35;
    private const float ChargeDistance = 420;
    private const float ChargeSpeed = 700;
    private const float WarningDuration = 0.85f;
    private const float RestDuration = 2.5f;
    private const float NormalDuration = 1.5f;

    [Export] public bool UseBoar { get; private set; } = true;
    [Export] public Form CurrentForm { get; private set; }
    [Export] public SpriteFrames BoarFrames { get; set; } = null!;
    [Export] public SpriteFrames DogFrames { get; set; } = null!;

    public override decimal IncomingPhysicalMultiplier => CurrentForm switch
    {
        Form.Warning or Form.Charging => 0.25m,
        Form.Exhausted => 1.5m,
        _ => 1m,
    };

    private SpriteFrames _normalFrames = null!;
    private Label _hint = null!;
    private Polygon2D _warning = null!;
    private readonly HashSet<long> _hitPeers = new();
    private float _remaining;
    private Vector2 _direction;
    private Form? _shownForm;
    private bool _shownBoar;

    public override void _Ready()
    {
        base._Ready();
        _normalFrames = AnimatedSprite!.SpriteFrames;
        _hint = GetNode<Label>("VisualRoot/Hint");
        _warning = GetNode<Polygon2D>("VisualRoot/Warning");
        PresentForm();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        PresentForm();
    }

    protected override bool AdvanceSpecialAttack(float delta)
    {
        float previousRemaining = _remaining;
        _remaining -= delta;
        switch (CurrentForm)
        {
            case Form.Normal:
                if (_remaining > 0 || IsAttacking || FindNearestTarget() is not { } target)
                    return false;

                Vector2 offset = target.GlobalPosition - GlobalPosition;
                if (Mathf.Abs(offset.X) > ChargeDistance || Mathf.Abs(offset.Y) > BearThiefLane.DepthTolerance)
                    return false;

                _direction = offset.X < 0 ? Vector2.Left : Vector2.Right;
                Velocity = Vector2.Zero;
                UpdateServerMovementState(_direction);
                CurrentForm = Form.Warning;
                _remaining = WarningDuration;
                _hitPeers.Clear();
                break;
            case Form.Warning:
                if (_remaining <= 0)
                {
                    CurrentForm = Form.Charging;
                    _remaining = ChargeDistance / ChargeSpeed;
                }
                break;
            case Form.Charging:
                float distance = ChargeSpeed * Mathf.Min(delta, previousRemaining);
                Vector2 before = GlobalPosition;
                GlobalPosition = ClampCharge(before + _direction * distance);
                Velocity = _direction * ChargeSpeed;
                UpdateServerMovementState(_direction);
                DamageCrossedPlayers(before);
                if (_remaining <= 0 || GlobalPosition.IsEqualApprox(before))
                {
                    CurrentForm = Form.Exhausted;
                    _remaining = RestDuration;
                    Velocity = Vector2.Zero;
                    UpdateServerMovementState(Vector2.Zero);
                }
                break;
            case Form.Exhausted:
                if (_remaining <= 0)
                {
                    CurrentForm = Form.Normal;
                    _remaining = NormalDuration;
                    UseBoar = !UseBoar;
                }
                break;
        }
        return true;
    }

    private Vector2 ClampCharge(Vector2 position)
    {
        Rect2 bounds = WorldMaps.GetBoundsAt(GlobalPosition);
        position.X = Mathf.Clamp(position.X, bounds.Position.X + 64, bounds.End.X - 64);
        return BearThiefLane.ClampPosition(position);
    }

    private void DamageCrossedPlayers(Vector2 before)
    {
        // Sweep the segment on the server. One hit per peer, even on slow frames.
        foreach (Node node in GetTree().GetNodesInGroup("player"))
        {
            if (node is not Player player || !player.CanAct || player.MapId != AreaId)
                continue;
            float forward = (player.GlobalPosition.X - before.X) * _direction.X;
            if (forward >= -ContactRadius && forward <= Mathf.Abs(GlobalPosition.X - before.X) + ContactRadius
                && Mathf.Abs(player.GlobalPosition.Y - before.Y) <= BearThiefLane.DepthTolerance
                && _hitPeers.Add(player.OwnerPeerId))
                TryAttack(player);
        }
    }

    private void PresentForm()
    {
        // The synchronizer can deliver the two properties on separate ticks.
        if (_shownForm == CurrentForm && _shownBoar == UseBoar)
            return;

        _shownBoar = UseBoar;
        _shownForm = CurrentForm;
        bool transformed = CurrentForm is Form.Warning or Form.Charging;
        AnimatedSprite!.SpriteFrames = transformed ? (UseBoar ? BoarFrames : DogFrames) : _normalFrames;
        AnimatedSprite.Scale = transformed ? new Vector2(0.42f, 0.42f) : Vector2.One;
        AnimatedSprite.Position = transformed ? Vector2.Zero : new Vector2(0, -2);
        AnimatedSprite.Play(CurrentForm == Form.Charging ? "walk" : "idle");
        _warning.Visible = CurrentForm == Form.Warning;
        if (_warning.Visible)
        {
            float side = MovementDirection.X < 0 ? -1 : 1;
            Vector2 end = ClampCharge(GlobalPosition + Vector2.Right * side * ChargeDistance);
            float length = Mathf.Abs(end.X - GlobalPosition.X) + ContactRadius;
            _warning.Scale = new Vector2(side * length / (ChargeDistance + ContactRadius), 1);
        }
        _hint.Text = CurrentForm switch
        {
            Form.Warning => "SAIA DA FAIXA!",
            Form.Charging => "INVESTIDA",
            Form.Exhausted => "VULNERÁVEL",
            _ => "OOLONG",
        };
        _hint.Modulate = CurrentForm == Form.Exhausted ? new Color("7fffc7") : new Color("ffce72");
    }
}
