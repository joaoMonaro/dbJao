using Xunit;

namespace GameBackend.Api.Tests;

public sealed class InventorySystemTests
{
    [Fact]
    public void CanBuyMultipleIndependentInstancesAndEquipWithSwap()
    {
        var bag = new global::InventoryState(Zeni: 500, Revision: 0);
        Guid firstGlovesId = Guid.CreateVersion7();
        Guid secondGlovesId = Guid.CreateVersion7();
        Guid bandId = Guid.CreateVersion7();

        Assert.True(bag.TryBuy(ItemRegistry.TrainingGlovesId, bag.Revision, nearKame: true, firstGlovesId, out bag, out _));
        Assert.True(bag.TryBuy(ItemRegistry.TrainingGlovesId, bag.Revision, nearKame: true, secondGlovesId, out bag, out _));
        Assert.True(bag.TryBuy(ItemRegistry.KiBandId, bag.Revision, nearKame: true, bandId, out bag, out _));
        Assert.Equal(220, bag.Zeni);
        Assert.Equal(3, bag.BagUsedCount);
        Assert.Equal(3, bag.Revision);
        Assert.NotEqual(firstGlovesId, secondGlovesId);

        Assert.True(bag.TryEquip(firstGlovesId, bag.Revision, out bag, out _));
        Assert.Equal(2, bag.BagUsedCount);
        Assert.Equal(firstGlovesId, bag.GetEquippedItem(EquipSlot.Hands)?.Id);

        // Equipping a second gloves instance swaps the first one back to the origin bag slot.
        int originSlot = bag.FindItem(secondGlovesId)!.BagSlot!.Value;
        Assert.True(bag.TryEquip(secondGlovesId, bag.Revision, out bag, out _));
        Assert.Equal(secondGlovesId, bag.GetEquippedItem(EquipSlot.Hands)?.Id);
        Assert.Equal(firstGlovesId, bag.GetBagItem(originSlot)?.Id);

        Assert.True(bag.TryEquip(bandId, bag.Revision, out bag, out _));
        Assert.Equal($"{ItemRegistry.TrainingGlovesId}|||{ItemRegistry.KiBandId}", bag.EquippedSignature);

        var stats = new CombatStats(1000, 1000, 1000, 1000);
        var boosted = global::InventoryState.Apply(stats, bag.EquippedSignature);
        Assert.Equal(1100, boosted.Attack);
        Assert.Equal(1000, boosted.Defense);
        Assert.Equal(1000, boosted.MaxHealth);
        Assert.Equal(1100, boosted.KiAttack);
    }

    [Fact]
    public void RejectsDuplicateGuidAndEnforcesBagCapacity()
    {
        var bag = new global::InventoryState(Zeni: 10000, Revision: 0);
        Guid reusedId = Guid.CreateVersion7();
        Assert.True(bag.TryAddItem(new ItemInstance(reusedId, ItemRegistry.TrainingGlovesId), out bag, out _));
        Assert.False(bag.TryAddItem(new ItemInstance(reusedId, ItemRegistry.TrainingGlovesId), out _, out _));

        for (int i = 1; i < global::InventoryState.BagCapacity; i++)
        {
            Assert.True(bag.TryAddItem(new ItemInstance(Guid.CreateVersion7(), ItemRegistry.TrainingGlovesId), out bag, out _));
        }
        Assert.Equal(global::InventoryState.BagCapacity, bag.BagUsedCount);
        Assert.False(bag.TryAddItem(new ItemInstance(Guid.CreateVersion7(), ItemRegistry.TurtleGiId), out _, out _));
        Assert.False(bag.TryBuy(ItemRegistry.TurtleGiId, bag.Revision, true, Guid.CreateVersion7(), out _, out _));

        // Equipping from a full bag works, then unequipping fails when no bag slot is free?
        // Actually equipping frees 1 slot, so equip succeeds; re-filling blocks unequip.
        Guid equippedId = bag.GetBagItem(0)!.Id;
        Assert.True(bag.TryEquip(equippedId, bag.Revision, out bag, out _));
        Assert.True(bag.TryAddItem(new ItemInstance(Guid.CreateVersion7(), ItemRegistry.KiBandId), out bag, out _));
        Assert.False(bag.TryUnequip(equippedId, bag.Revision, out _, out _));
    }

    [Fact]
    public void DropWorksFromBagOrEquippedAndSerializesCleanly()
    {
        var bag = new global::InventoryState(Zeni: 500, Revision: 0);
        Guid bootsId = Guid.CreateVersion7();
        Guid robeId = Guid.CreateVersion7();

        Assert.True(bag.TryAddItem(new ItemInstance(bootsId, ItemRegistry.DesertWindBootsId), out bag, out _));
        Assert.True(bag.TryAddItem(new ItemInstance(robeId, ItemRegistry.OolongSilkRobeId), out bag, out _));
        Assert.True(bag.TryEquip(bootsId, bag.Revision, out bag, out _));

        string json = bag.Serialize();
        Assert.True(global::InventoryState.TryDeserialize(json, out var roundTripped));
        Assert.Equal(bag.EquippedSignature, roundTripped.EquippedSignature);
        Assert.Equal(2, roundTripped.SafeItems.Count);

        Assert.True(bag.TryDrop(bootsId, bag.Revision, out bag, out ItemInstance? droppedBoots, out _));
        Assert.NotNull(droppedBoots);
        Assert.Null(droppedBoots.BagSlot);
        Assert.Null(droppedBoots.EquipSlot);
        Assert.Equal(global::InventoryState.EmptySignature, bag.EquippedSignature);
        Assert.Single(bag.SafeItems);

        Assert.True(bag.TryDrop(robeId, bag.Revision, out bag, out ItemInstance? droppedRobe, out _));
        Assert.NotNull(droppedRobe);
        Assert.Empty(bag.SafeItems);
    }

    [Fact]
    public void LootTableRollsDeterministicallyWithinConfiguredChances()
    {
        Assert.Equal(ItemRegistry.WolfFangGlovesId, EnemyLootTable.RollDrop("wolf", 0.05, 0.0));
        Assert.Null(EnemyLootTable.RollDrop("wolf", 0.25, 0.0));
        Assert.Equal(ItemRegistry.BearIronGauntletsId, EnemyLootTable.RollDrop("bear_thief", 0.59, 0.9));
        Assert.Equal(ItemRegistry.OolongSilkRobeId, EnemyLootTable.RollDrop("oolong", 0.1, 0.2));
        Assert.Equal(ItemRegistry.ScouterCharmId, EnemyLootTable.RollDrop("oolong", 0.1, 0.8));
        Assert.Equal(ItemRegistry.DesertWindBootsId, EnemyLootTable.RollDrop("yamcha", 0.2, 0.1));
        Assert.Null(EnemyLootTable.RollDrop("unknown_enemy", 0.0, 0.0));
    }
}
