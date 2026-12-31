using System;
using System.Collections.Generic;

public sealed record LootEntry(double DropChance, IReadOnlyList<string> ItemIds);

public static class EnemyLootTable
{
    private static readonly Dictionary<string, LootEntry> Tables = new(StringComparer.Ordinal)
    {
        ["wolf"] = new(0.12, [ItemRegistry.WolfFangGlovesId]),
        ["wild_boar"] = new(0.14, [ItemRegistry.BoarHideVestId]),
        ["guard_dog"] = new(0.15, [ItemRegistry.WolfFangGlovesId, ItemRegistry.BoarHideVestId]),
        ["bear_thief"] = new(0.60, [ItemRegistry.BearIronGauntletsId]),
        ["oolong"] = new(0.65, [ItemRegistry.OolongSilkRobeId, ItemRegistry.ScouterCharmId]),
        ["yamcha"] = new(0.75, [ItemRegistry.DesertWindBootsId, ItemRegistry.ScouterCharmId]),
    };

    public static bool TryGetEntry(string? enemyId, out LootEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(enemyId) && Tables.TryGetValue(enemyId.Trim(), out var found))
        {
            entry = found;
            return true;
        }
        entry = null!;
        return false;
    }

    public static string? RollDrop(string? enemyId) =>
        RollDrop(enemyId, Random.Shared.NextDouble(), Random.Shared.NextDouble());

    public static string? RollDrop(string? enemyId, double dropRoll01, double pickRoll01)
    {
        if (!TryGetEntry(enemyId, out var entry) || entry.ItemIds.Count == 0)
            return null;
        if (!double.IsFinite(dropRoll01) || dropRoll01 < 0.0 || dropRoll01 >= entry.DropChance)
            return null;
        double clampedPick = double.IsFinite(pickRoll01) ? Math.Clamp(pickRoll01, 0.0, 0.999999) : 0.0;
        int index = (int)Math.Floor(clampedPick * entry.ItemIds.Count);
        return entry.ItemIds[Math.Clamp(index, 0, entry.ItemIds.Count - 1)];
    }
}
