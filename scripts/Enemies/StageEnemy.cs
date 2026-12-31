using Godot;
using System;
using System.Collections.Generic;

public partial class StageEnemy : NpcBase
{
    private const decimal PhysicalAttackMultiplier = 1.0m;
    private static readonly StringName IdleAnimation = new("idle");
    private static readonly StringName WalkAnimation = new("walk");
    private static readonly StringName AttackAnimation = new("attack");
    private static readonly IPhysicalDamageCalculator PhysicalDamageCalculator =
        new PhysicalDamageCalculator();

    [Export] public string EnemyId { get; set; } = EnemyRegistry.WolfId;
    [Export] public bool IsStageBoss { get; set; }

    public event Action<StageEnemy>? ServerDied;
    public EnemyDefinition Definition { get; private set; } = null!;
    public long XpReward => Definition.XpReward;

    private readonly BossParticipationTracker _participation = new();
    private Player? _target;
    private float _attackCooldownRemaining;
    private float _attackVisualRemaining;
    private float _contactRemaining;
    private Vector2 _attackFacing;
    private bool InLane => WorldMaps.IsLane(AreaId);

    public override void _Ready()
    {
        try
        {
            Definition = EnemyRegistry.Get(EnemyId, AreaId);
            EnemyCombatStats stats = Definition.CalculateCombatStats();
            MaxHealth = stats.MaxHealth;
            Attack = stats.Attack;
            Defense = stats.Defense;
            MoveSpeed = Definition.MoveSpeed;
            RespawnDelay = IsStageBoss ? 300.0f : 3.0f;
        }
        catch (Exception exception) when (
            exception is ArgumentException or KeyNotFoundException or OverflowException)
        {
            GD.PushError($"[ENEMY] Configuração inválida em {GetPath()}: {exception.Message}");
            SetPhysicsProcess(false);
            return;
        }

        base._Ready();
        if (InLane && NetworkManager.RunningAsServer)
        {
            BearThiefLane.UseFootprint(GetNode<CollisionShape2D>("CollisionShape2D"), IsStageBoss ? 68 : 48);
            GlobalPosition = BearThiefLane.ClampPosition(GlobalPosition);
        }
        if (!NetworkManager.RunningAsServer)
            GetNode<Node2D>("VisualRoot").AddChild(new LaneShadow());
        UpdateAnimation();
        if (CanRunServerAi())
            LogServerAiActive();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!CanRunServerAi())
        {
            UpdateClientPresentation();
            UpdateAnimation();
            return;
        }

        float frameDelta = (float)delta;
        _attackCooldownRemaining = Mathf.Max(0, _attackCooldownRemaining - frameDelta);
        _attackVisualRemaining = Mathf.Max(0, _attackVisualRemaining - frameDelta);
        if (_attackVisualRemaining <= 0 && IsAttacking)
            SetServerAttacking(false);

        if (!CanAct)
            return;

        if (AdvanceSpecialAttack(frameDelta))
            return;

        if (_contactRemaining > 0)
        {
            _contactRemaining -= frameDelta;
            if (_contactRemaining <= 0.0001f)
                _contactRemaining = 0;
            if (_contactRemaining == 0 && IsValidTarget(_target))
            {
                Vector2 deltaToTarget = _target!.GlobalPosition - GlobalPosition;
                bool hits = IsStageBoss
                    ? BearThiefLane.CanPunch(deltaToTarget, _attackFacing, Definition.AttackRange)
                    : BearThiefLane.InReach(deltaToTarget, Definition.AttackRange);
                if (hits)
                    TryAttack(_target);
            }
            UpdateAnimation();
            return;
        }

        if (!IsValidTarget(_target))
            _target = FindNearestTarget();

        if (!IsValidTarget(_target))
        {
            Velocity = Vector2.Zero;
            UpdateServerMovementState(Vector2.Zero);
            UpdateAnimation();
            return;
        }

        Vector2 offset = _target!.GlobalPosition - GlobalPosition;
        bool inRange = InLane
            ? BearThiefLane.InReach(offset, Definition.AttackRange)
            : offset.Length() <= Definition.AttackRange;
        if (inRange)
        {
            Velocity = Vector2.Zero;
            UpdateServerMovementState(Vector2.Zero);
            if (_attackCooldownRemaining <= 0)
            {
                _attackCooldownRemaining = Definition.AttackCooldown;
                SetServerAttacking(true);
                _attackVisualRemaining = Mathf.Min(Definition.AttackCooldown, 0.6f);
                if (InLane)
                {
                    _contactRemaining = IsStageBoss ? BearThiefLane.SwordContact : BearThiefLane.WolfContact;
                    if (IsStageBoss)
                    {
                        // Replicate the committed side throughout the swing, even while stationary.
                        _attackFacing = offset.X < 0 ? Vector2.Left : Vector2.Right;
                        UpdateServerMovementState(_attackFacing);
                    }
                }
                else
                    TryAttack(_target);
            }
        }
        else
        {
            // Approach alongside the player instead of pushing into their body from behind.
            float separation = IsStageBoss ? 60 : 48;
            if (InLane && Mathf.Abs(offset.X) < separation && Mathf.Abs(offset.Y) > BearThiefLane.DepthTolerance)
                offset.X -= offset.X < 0 ? -separation : separation;
            Vector2 direction = offset.Normalized();
            Velocity = direction * MoveSpeed;
            MoveAndSlide();
            KeepInsideViewport();
            if (InLane)
                GlobalPosition = BearThiefLane.ClampPosition(GlobalPosition);
            UpdateServerMovementState(direction);
        }

        UpdateAnimation();
    }

    protected virtual bool AdvanceSpecialAttack(float delta) => false;

    protected override void OnDamageApplied(DamageInfo damageInfo)
    {
        if (IsStageBoss && damageInfo.SourceType == DamageSourceType.Player
            && damageInfo.AttackerPeerId is > NetworkConstants.ServerPeerId and <= int.MaxValue)
        {
            _participation.Register(checked((int)damageInfo.AttackerPeerId));
        }
    }

    protected override void OnKilled(DamageInfo killingBlow)
    {
        if (!CanRunServerAi())
            return;

        if (IsStageBoss)
        {
            ResolveBossRewards();
            TryDropLoot();
            return;
        }

        if (TryResolvePlayer(killingBlow.AttackerPeerId, out Player? killer))
        {
            GrantXp(killer);
            if (WorldMaps.IsHuntRoom(AreaId))
                killer.Health.Heal(Math.Max(1, killer.MaxHealth / 5));
        }
        TryDropLoot();
    }

    private void TryDropLoot()
    {
        if (!CanRunServerAi())
            return;
        string? definitionId = EnemyLootTable.RollDrop(EnemyId);
        if (definitionId is null || GetTree().CurrentScene is not NetworkManager manager)
            return;
        Vector2 jitter = new(
            (float)(Random.Shared.NextDouble() * 40.0 - 20.0),
            (float)(Random.Shared.NextDouble() * 16.0 - 8.0));
        var item = new ItemInstance(Guid.CreateVersion7(), definitionId, Quantity: 1);
        manager.SpawnWorldItem(item, AreaId, GlobalPosition + jitter);
        GD.Print($"[LOOT] {EnemyId} dropou '{definitionId}' ({item.Id:N}) em {AreaId}.");
    }

    protected override void OnDied()
    {
        _contactRemaining = 0;
        _target = null;
        Velocity = Vector2.Zero;
        ServerDied?.Invoke(this);
    }

    protected Player? FindNearestTarget()
    {
        Player? nearest = null;
        float nearestDistanceSquared = Definition.DetectionRange * Definition.DetectionRange;
        foreach (Node node in GetTree().GetNodesInGroup("player"))
        {
            if (node is not Player player || !player.CanAct || player.MapId != AreaId)
                continue;

            float distanceSquared = GlobalPosition.DistanceSquaredTo(player.GlobalPosition);
            if (distanceSquared > nearestDistanceSquared)
                continue;

            nearest = player;
            nearestDistanceSquared = distanceSquared;
        }

        return nearest;
    }

    private bool IsValidTarget(Player? player) =>
        GodotObject.IsInstanceValid(player) && player!.CanAct && player.MapId == AreaId
        && GlobalPosition.DistanceSquaredTo(player.GlobalPosition)
            <= Definition.DetectionRange * Definition.DetectionRange;

    protected void TryAttack(Player player)
    {
        long damage;
        try
        {
            damage = PhysicalDamageCalculator.Calculate(
                Attack,
                player.Defense,
                PhysicalAttackMultiplier);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            GD.PushError($"[COMBAT] Stats inválidos para {Name}: {exception.Message}");
            return;
        }

        DamageInfo damageInfo = new(DamageSourceType.Npc, EnemyId, damage, GlobalPosition);
        player.ApplyServerDamage(damageInfo);
    }

    private void ResolveBossRewards()
    {
        IReadOnlyList<int> eligible = _participation.GetEligibleParticipants(peerId =>
            TryResolvePlayer(peerId, out Player? player) && player.MapId == AreaId);

        foreach (int peerId in eligible)
        {
            if (!TryResolvePlayer(peerId, out Player? player))
                continue;

            GrantXp(player);
            if (GetTree().CurrentScene is not NetworkManager manager
                || !manager.CompleteStageForPlayer(player, EnemyId))
            {
                player.TryCompleteStage(EnemyId);
            }
        }

        GD.Print(
            $"[STAGE] {Definition.Name} derrotado; {eligible.Count} participante(s) elegível(is).");
    }

    private void GrantXp(Player player)
    {
        if (XpReward <= 0 || !player.AddXp(XpReward))
        {
            GD.PushWarning($"[XP] Recompensa de {EnemyId} não pôde ser concedida.");
            return;
        }

        player.GrantZeni(XpReward / 5);
        GD.Print($"[XP] {EnemyId} concedeu {XpReward} XP para {player.CharacterId}.");
    }

    private bool TryResolvePlayer(long peerId, out Player player)
    {
        player = null!;
        if (peerId is <= NetworkConstants.ServerPeerId or > int.MaxValue)
            return false;

        Node? players = GetTree().CurrentScene?.GetNodeOrNull("Players");
        Player? resolved = players?.GetNodeOrNull<Player>(checked((int)peerId).ToString());
        if (resolved is null || resolved.OwnerPeerId != peerId
            || string.IsNullOrWhiteSpace(resolved.CharacterId))
        {
            return false;
        }

        player = resolved;
        return true;
    }

    private void UpdateAnimation()
    {
        if (AnimatedSprite is null || IsDead || IsRespawning)
            return;

        StringName animation = IsAttacking
            ? AttackAnimation
            : AiState == MovingAiState ? WalkAnimation : IdleAnimation;
        if (AnimatedSprite.Animation != animation)
            AnimatedSprite.Play(animation);
    }
}
