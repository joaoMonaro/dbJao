using Godot;
using System;
using System.Collections.Generic;

public partial class Player
{
    private const float KiPerPoint = 0.2f;
    private const float CastDuration = 0.35f;
    private float _kiRegenTimer;
    private float _skillCooldown;
    private ulong _nextCastRequest;

    // Replicate tenths only, leaving the authoritative timer at physics precision.
    [Export] public int SkillTicks { get; private set; }

    private void TickSkill(float delta)
    {
        _skillCooldown = Mathf.Max(0, _skillCooldown - delta);
        SkillTicks = Mathf.CeilToInt(_skillCooldown * 10f);
        if (!CanAct || CurrentMana >= MaxMana)
            return;
        _kiRegenTimer += delta;
        int points = (int)(_kiRegenTimer / KiPerPoint);
        if (points > 0)
        {
            _kiRegenTimer -= points * KiPerPoint;
            CurrentMana += points;
        }
    }

    public void CastSkill()
    {
        if (!NetworkManager.RunningAsServer && OwnerPeerId == Multiplayer.GetUniqueId()
            && CanAct && !InventoryOpen && SkillTicks == 0 && CurrentMana >= ActiveCharacterDefinition.Skill.Cost)
            RpcId(NetworkConstants.ServerPeerId, MethodName.RequestSkill);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestSkill()
    {
        if (!TryValidateSender(out _, "magia"))
            return;
        ulong now = Time.GetTicksMsec();
        if (now < _nextCastRequest)
            return;
        _nextCastRequest = now + 150;
        if (!TryCastSkill() && SkillTicks == 0 && !IsAttacking && _attackCooldownRemaining <= 0
            && CurrentMana >= ActiveCharacterDefinition.Skill.Cost && CanAct && IsPeerConnected(OwnerPeerId))
            RpcId(OwnerPeerId, MethodName.NotifySkillMissed);
    }

    [Signal] public delegate void SkillMissedEventHandler();

    [Rpc(MultiplayerApi.RpcMode.Authority)]
    private void NotifySkillMissed()
    {
        if (!NetworkManager.RunningAsServer && OwnerPeerId == Multiplayer.GetUniqueId())
            EmitSignal(SignalName.SkillMissed);
    }

    private bool ValidSkillTarget(NpcBase npc, FighterSkill skill, bool auto)
    {
        if (npc.IsQueuedForDeletion() || !npc.CanAct || npc.AreaId != MapId
            || (auto && (npc is not StageEnemy stage || stage.IsStageBoss)))
            return false;
        Vector2 offset = npc.GlobalPosition - GlobalPosition;
        if (!offset.IsFinite() || offset.LengthSquared() > skill.Range * skill.Range)
            return false;
        return !InLane || skill.Pattern == SkillPattern.Shot
            || Mathf.Abs(offset.Y) <= BearThiefLane.DepthTolerance;
    }

    // The client sends no target, position, multiplier, cost or fighter id.
    internal bool TryCastSkill(StageEnemy? huntTarget = null)
    {
        FighterSkill skill = ActiveCharacterDefinition.Skill;
        if (!NetworkManager.RunningAsServer || !Multiplayer.IsServer() || !CanAct
            || IsAttacking || _attackCooldownRemaining > 0 || _skillCooldown > 0
            || CurrentMana < skill.Cost || _savingFighter || !GlobalPosition.IsFinite()
            || MapId == WorldMaps.KameHouse || !GetMapBounds().HasPoint(GlobalPosition))
            return false;

        bool auto = huntTarget != null || IsAutoHunting;
        if (huntTarget != null && (!IsInstanceValid(huntTarget) || !ValidSkillTarget(huntTarget, skill, true)))
            return false;
        List<NpcBase> targets = [];
        foreach (Node node in GetTree().GetNodesInGroup("npc"))
            if (node is NpcBase npc && ValidSkillTarget(npc, skill, auto))
                targets.Add(npc);
        if (targets.Count == 0)
            return false;

        targets.Sort((a, b) => GlobalPosition.DistanceSquaredTo(a.GlobalPosition)
            .CompareTo(GlobalPosition.DistanceSquaredTo(b.GlobalPosition)));
        NpcBase primary = huntTarget ?? targets[0];
        Vector2 impact = primary.GlobalPosition;
        Vector2 origin = GlobalPosition;
        Vector2 aim = (impact - origin).Normalized();
        if (aim == Vector2.Zero)
            aim = FacingDirection;

        bool Affects(NpcBase enemy)
        {
            Vector2 offset = enemy.GlobalPosition - origin;
            return skill.Pattern switch
            {
                SkillPattern.Pulse or SkillPattern.Quake or SkillPattern.Pierce => true,
                SkillPattern.Blast => impact.DistanceSquaredTo(enemy.GlobalPosition) <= 125 * 125,
                SkillPattern.Beam => offset.Dot(aim) >= 0 && Mathf.Abs(offset.Cross(aim)) <= 35,
                _ => false
            };
        }

        int limit = skill.Pattern switch
        {
            SkillPattern.Pulse => 3,
            SkillPattern.Quake => 5,
            SkillPattern.Pierce => 2,
            SkillPattern.Blast => 4,
            SkillPattern.Beam => 6,
            _ => 1
        };
        long power = CurrentCombatStats.KiAttack;
        if (skill.Pattern == SkillPattern.Quake)
            power = (long)Math.Min(long.MaxValue, (decimal)power + CurrentCombatStats.Attack / 2);
        if (power <= 0)
            return false;

        var hits = new List<Vector2>(limit);
        bool Hit(NpcBase enemy)
        {
            decimal scale = skill.Multiplier;
            if (skill.Pattern == SkillPattern.Finisher && enemy.Health.CurrentHealth * 5L <= enemy.Health.MaxHealth * 2L)
                scale *= 2;
            long defense = skill.Pattern == SkillPattern.Pierce ? enemy.Defense / 2 : enemy.Defense;
            Vector2 position = enemy.GlobalPosition;
            int health = enemy.Health.CurrentHealth;
            if (!ApplyStrike(enemy, power, defense, scale, out long damage))
                return false;
            hits.Add(position);
            if (skill.Pattern == SkillPattern.Drain)
            {
                int heal = (int)Math.Min(Math.Min(damage, health), Math.Max(1, MaxHealth * 12L / 100));
                Health.Heal(Math.Min(heal, MaxHealth - CurrentHealth));
            }
            return true;
        }

        if (!Hit(primary))
            return false;
        FacingDirection = aim.X < 0 ? Vector2.Left : Vector2.Right;
        CurrentMana -= skill.Cost;
        _kiRegenTimer = 0;
        _skillCooldown = skill.Cooldown;
        SkillTicks = Mathf.CeilToInt(_skillCooldown * 10);
        _attackCooldownRemaining = Mathf.Max(AttackCooldown, CastDuration);
        _attackActionRemaining = CastDuration;
        _attackElapsed = 0;
        _impactPending = false;
        IsAttacking = true;
        foreach (var enemy in targets)
        {
            if (hits.Count >= limit)
                break;
            if (enemy != primary && IsInstanceValid(enemy) && enemy.CanAct && Affects(enemy))
                Hit(enemy);
        }

        if (IsPeerConnected(OwnerPeerId))
            Rpc(MethodName.ShowSkill, MapId, ActiveCharacterId, origin, hits.ToArray());
        return true;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowSkill(string area, string id, Vector2 start, Vector2[] hits)
    {
        if (NetworkManager.RunningAsServer || area != MapId || !Visible || hits.Length == 0)
            return;
        if (GetTree().CurrentScene is not Node root || !CharacterRegistry.TryGet(id, out var definition))
            return;
        var effect = new SkillEffect();
        root.AddChild(effect);
        effect.Play(definition.Skill, start, hits);
    }
}
