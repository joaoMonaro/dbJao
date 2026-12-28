using System.Collections.Generic;
using Xunit;

namespace GameBackend.Api.Tests;

public sealed class PlayableCharacterTests
{
    private static readonly CombatStatsCalculator Calculator = new();

    [Fact]
    public void RegistryResolvesConfiguredGoku()
    {
        CharacterDefinition goku = CharacterRegistry.Get("goku");

        Assert.Equal("goku", goku.Id);
        Assert.Equal("Goku", goku.Name);
        Assert.Equal(1.10m, goku.AttackMultiplier);
        Assert.Equal(0.95m, goku.DefenseMultiplier);
        Assert.Equal(0.90m, goku.KiAttackMultiplier);
        Assert.Equal(1.05m, goku.MaxHealthMultiplier);
        Assert.Equal("res://scenes/Player.tscn", goku.PlayerScenePath);
        Assert.Equal(
            "res://assets/player_hub/goku_portrait.tres",
            goku.PortraitTexturePath);
    }

    [Fact]
    public void RegistryTreatsUnknownIdExplicitly()
    {
        Assert.False(CharacterRegistry.Contains("vegeta"));
        Assert.False(CharacterRegistry.TryGet("vegeta", out _));
        Assert.Throws<KeyNotFoundException>(() => CharacterRegistry.Get("vegeta"));

        CharacterDefinition fallback = CharacterRegistry.ResolveOrDefault(
            "vegeta",
            out bool usedFallback);
        Assert.True(usedFallback);
        Assert.Same(CharacterRegistry.Default, fallback);
    }

    [Fact]
    public void GokuDistributesPowerAcrossFourAttributes()
    {
        CombatStats stats = Calculator.Calculate(10_000, CharacterRegistry.Get("goku"));

        Assert.Equal(new CombatStats(11_000, 9_500, 9_000, 10_500), stats);
    }

    [Fact]
    public void DifferentMultipliersProduceIndependentStats()
    {
        CharacterDefinition definition = TestDefinition(1.40m, 0.70m, 0.10m, 1.25m);

        CombatStats stats = Calculator.Calculate(10_000, definition);

        Assert.Equal(new CombatStats(14_000, 7_000, 1_000, 12_500), stats);
    }

    [Fact]
    public void DecimalResultsAlwaysRoundDown()
    {
        CharacterDefinition definition = TestDefinition(0.70m, 0.70m, 0.70m);

        CombatStats stats = Calculator.Calculate(12_345, definition);

        Assert.Equal(new CombatStats(8_641, 8_641, 8_641, 12_345), stats);
    }

    [Fact]
    public void SelectingAnotherDefinitionDoesNotChangeSharedBattlePower()
    {
        const long battlePower = 50_000;
        CharacterDefinition stronger = TestDefinition(1.40m, 0.80m, 1.60m);

        CombatStats gokuStats = Calculator.Calculate(battlePower, CharacterRegistry.Default);
        CombatStats strongerStats = Calculator.Calculate(battlePower, stronger);

        Assert.Equal(50_000, battlePower);
        Assert.Equal(55_000, gokuStats.Attack);
        Assert.Equal(70_000, strongerStats.Attack);
    }

    [Fact]
    public void DerivedStatsSaturateAtLongLimit()
    {
        CharacterDefinition definition = TestDefinition(1.80m, 1.80m, 1.80m);

        CombatStats stats = Calculator.Calculate(long.MaxValue, definition);

        Assert.Equal(
            new CombatStats(long.MaxValue, long.MaxValue, long.MaxValue, long.MaxValue),
            stats);
    }

    [Theory]
    [InlineData("goku", 400, 1100, 950, 1050, 900)]
    [InlineData("oolong", 400, 800, 900, 1400, 900)]
    [InlineData("bulma", 440, 650, 900, 1050, 1800)]
    [InlineData("bear_thief", 440, 1350, 1150, 1500, 400)]
    [InlineData("yamcha", 480, 1750, 1000, 1100, 950)]
    [InlineData("monster_carrot", 480, 850, 1100, 1200, 1650)]
    [InlineData("pilaf", 520, 900, 1500, 1200, 1600)]
    [InlineData("kame", 560, 1250, 1100, 1200, 2050)]
    public void RosterUsesAccountPowerAndRarityBudget(string id, int budget,
        int attack, int defense, int life, int magic)
    {
        var entry = CharacterRegistry.Get(id);
        Assert.Equal(budget, entry.TotalPercent);
        Assert.Equal(400 + 40 * (int)entry.Rarity, budget);
        Assert.Equal(new CombatStats(attack, defense, magic, life), Calculator.Calculate(1000, entry));
    }

    private static CharacterDefinition TestDefinition(
        decimal attack,
        decimal defense,
        decimal kiAttack,
        decimal maxHealth = 1.00m) =>
        new(
            "test",
            "Test",
            attack,
            defense,
            kiAttack,
            maxHealth,
            "res://test.tscn",
            "res://test.png");
}
