using Xunit;

namespace GameBackend.Api.Tests;

public sealed class BearThiefStageRulesTests
{
    [Fact]
    public void WolfSlotsNeverExceedFiveAndFillGradually()
    {
        RespawnSlotController rules = new(5, 3);
        Assert.Equal(0, rules.GetInitialSpawnCount(hasPlayers: false));
        Assert.Equal(5, rules.GetInitialSpawnCount(hasPlayers: true));
        for (int index = 0; index < 5; index++)
            Assert.True(rules.TryRegisterSpawn());

        Assert.Equal(5, rules.AliveCount);
        Assert.False(rules.TryRegisterSpawn());
        Assert.False(rules.Advance(30, hasPlayers: true));

        rules.RegisterDeath();
        rules.RegisterDeath();
        rules.RegisterDeath();
        Assert.Equal(2, rules.AliveCount);
        Assert.False(rules.Advance(2.99, hasPlayers: true));
        Assert.True(rules.Advance(0.01, hasPlayers: true));
        Assert.True(rules.TryRegisterSpawn());
        Assert.Equal(3, rules.AliveCount);
        Assert.False(rules.Advance(2.99, hasPlayers: true));
        Assert.True(rules.Advance(0.01, hasPlayers: true));
        Assert.True(rules.TryRegisterSpawn());
        Assert.Equal(4, rules.AliveCount);
    }

    [Fact]
    public void WolfRespawnPausesWithoutPlayers()
    {
        RespawnSlotController rules = new(5, 3);
        for (int index = 0; index < 5; index++)
            rules.TryRegisterSpawn();
        rules.RegisterDeath();

        Assert.False(rules.Advance(30, hasPlayers: false));
        Assert.Equal(3, rules.RemainingDelaySeconds);
        Assert.False(rules.Advance(2.9, hasPlayers: true));
        Assert.True(rules.Advance(0.1, hasPlayers: true));
    }

    [Fact]
    public void BossIsUniqueAndCooldownStartsOnDeath()
    {
        BossRespawnController rules = new(300);
        Assert.True(rules.TryRegisterSpawn(hasPlayers: true));
        Assert.False(rules.TryRegisterSpawn(hasPlayers: true));
        Assert.Equal(0, rules.RemainingCooldownSeconds);

        rules.RegisterDeath();
        Assert.Equal(300, rules.RemainingCooldownSeconds);
        rules.Advance(299.9);
        Assert.False(rules.CanSpawn(hasPlayers: true));
        rules.Advance(0.1);
        Assert.False(rules.CanSpawn(hasPlayers: false));
        Assert.True(rules.CanSpawn(hasPlayers: true));

        BossRespawnController afterRestart = new(300);
        Assert.True(afterRestart.CanSpawn(hasPlayers: true));
    }

    [Fact]
    public void ParticipationIsUniqueAndFilteredAtDeath()
    {
        BossParticipationTracker tracker = new();
        Assert.True(tracker.Register(2));
        Assert.False(tracker.Register(2));
        Assert.True(tracker.Register(3));
        Assert.True(tracker.Register(4));
        Assert.False(tracker.Register(1));

        Assert.Equal([2, 4], tracker.GetEligibleParticipants(peerId => peerId != 3));
    }

    [Theory]
    [InlineData(StageAreaIds.Oolong01, 1, StageAreaIds.Oolong02, StageEntrySide.Left)]
    [InlineData(StageAreaIds.Oolong02, -1, StageAreaIds.Oolong01, StageEntrySide.Right)]
    [InlineData(StageAreaIds.Oolong02, 1, StageAreaIds.OolongBoss, StageEntrySide.Left)]
    [InlineData(StageAreaIds.OolongBoss, -1, StageAreaIds.Oolong02, StageEntrySide.Right)]
    [InlineData(StageAreaIds.Yamcha01, 1, StageAreaIds.Yamcha02, StageEntrySide.Left)]
    [InlineData(StageAreaIds.Yamcha02, -1, StageAreaIds.Yamcha01, StageEntrySide.Right)]
    [InlineData(StageAreaIds.Yamcha02, 1, StageAreaIds.YamchaBoss, StageEntrySide.Left)]
    [InlineData(StageAreaIds.YamchaBoss, -1, StageAreaIds.Yamcha02, StageEntrySide.Right)]
    [InlineData(StageAreaIds.BearThief01, 1, StageAreaIds.BearThief02, StageEntrySide.Left)]
    [InlineData(StageAreaIds.BearThief02, -1, StageAreaIds.BearThief01, StageEntrySide.Right)]
    [InlineData(StageAreaIds.BearThief02, 1, StageAreaIds.BearThief03, StageEntrySide.Left)]
    [InlineData(StageAreaIds.BearThief03, -1, StageAreaIds.BearThief02, StageEntrySide.Right)]
    [InlineData(StageAreaIds.BearThief03, 1, StageAreaIds.BearThiefBoss, StageEntrySide.Left)]
    [InlineData(StageAreaIds.BearThiefBoss, -1, StageAreaIds.BearThief03, StageEntrySide.Right)]
    public void RouteUsesCorrectAreaAndEntrySide(
        string source,
        int direction,
        string target,
        StageEntrySide entrySide)
    {
        Assert.True(StageRoute.TryGetTransition(source, direction, out StageTransition result));
        Assert.Equal(target, result.TargetAreaId);
        Assert.Equal(entrySide, result.EntrySide);
    }

    [Theory]
    [InlineData(StageAreaIds.BearThief01, 10, 5, 1, 25)]
    [InlineData(StageAreaIds.BearThief02, 110, 5, 7, 40)]
    [InlineData(StageAreaIds.BearThief03, 410, 5, 28, 65)]
    [InlineData(StageAreaIds.BearThiefBoss, 810, 17, 112, 500)]
    public void EncounterAtEntryPowerIsSurvivable(
        string area, long power, int punches, long incomingDamage, int xp)
    {
        bool boss = area == StageAreaIds.BearThiefBoss;
        EnemyDefinition enemy = EnemyRegistry.Get(boss ? EnemyRegistry.BearThiefId : EnemyRegistry.WolfId, area);
        EnemyCombatStats stats = enemy.CalculateCombatStats();
        var damage = new PhysicalDamageCalculator();
        long outgoing = damage.Calculate(power, stats.Defense, 1m);
        long incoming = damage.Calculate(stats.Attack, power, 1m);
        Assert.Equal(punches, (stats.MaxHealth + outgoing - 1) / outgoing);
        Assert.Equal(incomingDamage, incoming);
        Assert.Equal(xp, enemy.XpReward);

        // Assume the enemy strikes first and the player attacks every 0.6 s.
        long hits = 1 + (long)System.Math.Floor(((punches - 1) * 0.6 + 0.1) / enemy.AttackCooldown);
        Assert.True(hits * incoming < power);
        if (!boss)
            Assert.True(hits * incoming <= power / 5, "Wolf damage exceeds recovery per kill.");
    }
}
