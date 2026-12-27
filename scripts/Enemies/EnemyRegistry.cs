using System.Collections.Generic;

public static class EnemyRegistry
{
    public const string WolfId = "wolf";
    public const string BearThiefId = "bear_thief";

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

    public static EnemyDefinition Get(string id, string? areaId = null) =>
        id?.Trim() switch
        {
            WolfId when areaId == StageAreaIds.BearThief02 => SecondWolf,
            WolfId when areaId == StageAreaIds.BearThief03 => ThirdWolf,
            WolfId => FirstWolf,
            BearThiefId => BearThief,
            _ => throw new KeyNotFoundException($"Inimigo desconhecido: '{id}'."),
        };
}
