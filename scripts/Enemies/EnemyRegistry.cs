using System.Collections.Generic;

public static class EnemyRegistry
{
    public const string WolfId = "wolf";
    public const string BearThiefId = StageIds.BearThief;
    public const string BoarId = "wild_boar";
    public const string DogId = "guard_dog";
    public const string YamchaId = StageIds.Yamcha;
    public const string OolongId = StageIds.Oolong;

    // The first level raises Goku from 10 to 110 power. Each room has a fixed
    // tier so players sharing a spawn see the same enemy regardless of level.
    private static readonly EnemyDefinition FirstWolf = new(
        WolfId, "Wolf", 10, 0.40m, 0.50m, 3.00m,
        xpReward: 25, moveSpeed: 85, detectionRange: 170,
        attackRange: 62, attackCooldown: 2.4f);
    private static readonly EnemyDefinition SecondWolf = new(
        WolfId, "Wolf", 110, 0.30m, 0.60m, 3.00m,
        xpReward: 40, moveSpeed: 95, detectionRange: 190,
        attackRange: 62, attackCooldown: 2.0f);
    private static readonly EnemyDefinition ThirdWolf = new(
        WolfId, "Wolf", 410, 0.30m, 0.60m, 3.00m,
        xpReward: 65, moveSpeed: 105, detectionRange: 210,
        attackRange: 62, attackCooldown: 1.8f);
    private static readonly EnemyDefinition BearThief = new(
        BearThiefId, "Bear Thief", 810, 0.45m, 0.60m, 10.00m,
        xpReward: 500, moveSpeed: 75, detectionRange: 620,
        attackRange: 82, attackCooldown: 1.8f);

    private static readonly EnemyDefinition Boar = new(
        BoarId, "Javali", 1010, 0.32m, 0.55m, 3.00m,
        xpReward: 95, moveSpeed: 110, detectionRange: 195,
        attackRange: 64, attackCooldown: 2.0f);
    private static readonly EnemyDefinition Dog = new(
        DogId, "Cão de guarda", 1410, 0.33m, 0.60m, 3.00m,
        xpReward: 125, moveSpeed: 135, detectionRange: 220,
        attackRange: 64, attackCooldown: 1.7f);
    private static readonly EnemyDefinition Oolong = new(
        OolongId, "Oolong", 1810, 0.44m, 0.60m, 8.00m,
        xpReward: 850, moveSpeed: 125, detectionRange: 700,
        attackRange: 74, attackCooldown: 1.8f);

    private static readonly EnemyDefinition DesertDog = new(
        DogId, "Cão das dunas", 2010, 0.32m, 0.60m, 3.00m,
        xpReward: 155, moveSpeed: 140, detectionRange: 225,
        attackRange: 64, attackCooldown: 1.7f);
    private static readonly EnemyDefinition DesertWolf = new(
        WolfId, "Lobo do cânion", 2410, 0.34m, 0.60m, 3.00m,
        xpReward: 185, moveSpeed: 150, detectionRange: 235,
        attackRange: 64, attackCooldown: 1.6f);
    private static readonly EnemyDefinition Yamcha = new(
        YamchaId, "Yamcha", 2810, 0.45m, 0.60m, 8.00m,
        xpReward: 1200, moveSpeed: 145, detectionRange: 730,
        attackRange: 78, attackCooldown: 1.6f);

    public static EnemyDefinition Get(string id, string? areaId = null) =>
        id?.Trim() switch
        {
            WolfId when areaId == StageAreaIds.BearThief02 => SecondWolf,
            WolfId when areaId == StageAreaIds.BearThief03 => ThirdWolf,
            WolfId when areaId == StageAreaIds.Yamcha02 => DesertWolf,
            DogId when areaId == StageAreaIds.Yamcha01 => DesertDog,
            YamchaId => Yamcha,
            WolfId => FirstWolf,
            BoarId => Boar,
            DogId => Dog,
            OolongId => Oolong,
            BearThiefId => BearThief,
            _ => throw new KeyNotFoundException($"Inimigo desconhecido: '{id}'."),
        };
}
