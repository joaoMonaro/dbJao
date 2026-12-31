using Godot;
using System;

public partial class ShopIntegrationTest : NetworkManager
{
    public override void _Ready()
    {
        try
        {
            var merchant = GD.Load<PackedScene>("res://scenes/MasterKame.tscn").Instantiate<Node2D>();
            AddChild(merchant);
            var players = new Node2D { Name = "Players" };
            AddChild(players);
            var worldItems = new Node2D { Name = "WorldItems" };
            AddChild(worldItems);

            Player hero = CreateHero(2, "shop-test-a", 1810, merchant.Position);
            players.AddChild(hero);
            Player friend = CreateHero(3, "shop-test-b", 1810, merchant.Position + new Vector2(30, 0));
            players.AddChild(friend);

            Assert(hero.NearKame && !hero.TryBuyGear(ItemRegistry.TrainingGlovesId, 0, out _),
                "Comprar exige conversar com o Mestre.");
            hero.Position += new Vector2(300, 0);
            Assert(!hero.NearKame, "Interação fora de alcance.");

            InventoryState bag = hero.Inventory;
            Guid id1 = Guid.CreateVersion7();
            Guid id2 = Guid.CreateVersion7();
            Assert(!bag.TryBuy("item_inexistente", 0, true, id1, out _, out _)
                && !bag.TryEquip(id1, 0, out _, out _)
                && !bag.TryBuy(ItemRegistry.TurtleGiId, 0, true, id1, out _, out _),
                "Pedido inválido aceito.");

            // Compra múltipla de instâncias independentes
            bag = bag.Earn(500);
            Assert(bag.TryBuy(ItemRegistry.TrainingGlovesId, bag.Revision, true, id1, out bag, out _)
                && bag.TryBuy(ItemRegistry.TrainingGlovesId, bag.Revision, true, id2, out bag, out _)
                && bag.Zeni == 440 && bag.BagUsedCount == 2 && id1 != id2,
                "Compra múltipla ou instâncias independentes falharam.");

            // Equipar + swap
            Assert(bag.TryEquip(id1, bag.Revision, out bag, out _)
                && bag.GetEquippedItem(EquipSlot.Hands)?.Id == id1,
                "Equipar primeira luva falhou.");
            Assert(bag.TryEquip(id2, bag.Revision, out bag, out _)
                && bag.GetEquippedItem(EquipSlot.Hands)?.Id == id2
                && bag.FindItem(id1)?.BagSlot is not null,
                "Swap de equipamento falhou.");

            // Comprar e equipar os 4 slots (incluindo KiBand)
            Guid giId = Guid.CreateVersion7();
            Guid bootsId = Guid.CreateVersion7();
            Guid bandId = Guid.CreateVersion7();
            Assert(bag.TryBuy(ItemRegistry.TurtleGiId, bag.Revision, true, giId, out bag, out _)
                && bag.TryEquip(giId, bag.Revision, out bag, out _)
                && bag.TryBuy(ItemRegistry.TravelBootsId, bag.Revision, true, bootsId, out bag, out _)
                && bag.TryEquip(bootsId, bag.Revision, out bag, out _)
                && bag.TryBuy(ItemRegistry.KiBandId, bag.Revision, true, bandId, out bag, out _)
                && bag.TryEquip(bandId, bag.Revision, out bag, out _),
                "Falha ao equipar os 4 slots.");

            var basic = new CombatStatsCalculator().Calculate(1810, CharacterRegistry.Default);
            var active = InventoryState.Apply(basic, bag.EquippedSignature);
            Assert(active.Attack > basic.Attack
                && active.Defense > basic.Defense
                && active.MaxHealth > basic.MaxHealth
                && active.KiAttack > basic.KiAttack,
                "Os 4 bônus de equipamento não foram aplicados.");

            // Proteção de vida ao remover/dropar botas
            hero.ApplyAuthenticatedInitialState(new AuthenticatedCharacterData
            {
                CharacterId = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                CharacterName = "Drop",
                BaseBattlePower = 1000,
                CurrentHealth = 900,
                MaxHealth = 1260,
                CollectedFighters = ["goku"],
                Inventory = new(100, 1, [new ItemInstance(bootsId, ItemRegistry.TravelBootsId, 1, null, "feet")]),
                MapId = WorldMaps.KameHouse,
            });
            hero.Position = merchant.Position;
            hero.Health.CurrentHealth = 150;
            Assert(!hero.TryUnequipGear(bootsId, 1, out _), "Permitiu desequipar botas causando morte.");
            Assert(!hero.TryDropGear(bootsId, 1, out _, out _), "Permitiu dropar botas causando morte.");
            hero.Health.CurrentHealth = hero.MaxHealth;

            // Drop -> WorldItem -> Pickup por outro jogador + bloqueio de coleta dupla
            Assert(hero.TryDropGear(bootsId, 1, out ItemInstance? dropped, out _) && dropped is not null,
                "Drop da bota falhou.");
            Assert(hero.Inventory.SafeItems.Count == 0 && hero.EquippedSignature == InventoryState.EmptySignature,
                "Item permaneceu na mochila após o drop.");

            var worldItem = GD.Load<PackedScene>("res://scenes/WorldItem.tscn").Instantiate<WorldItem>();
            worldItem.ItemInstanceId = dropped!.Id;
            worldItem.AreaId = WorldMaps.KameHouse;
            worldItem.DefinitionId = dropped.DefinitionId;
            worldItem.Quantity = dropped.Quantity;
            worldItem.GlobalPosition = friend.GlobalPosition;
            worldItems.AddChild(worldItem);

            Assert(friend.TryPickupWorldItem(worldItem, out _)
                && friend.Inventory.FindItem(bootsId) is not null,
                "Outro jogador não conseguiu pegar o item dropado.");
            Assert(!hero.TryPickupWorldItem(worldItem, out _),
                "Coleta dupla foi permitida!");

            // Troca de lutador na Bulma preservando os 4 slots
            var bulma = GD.Load<PackedScene>("res://scenes/Bulma.tscn").Instantiate<Node2D>();
            AddChild(bulma);
            bulma.Position = new Vector2(540, 642);
            hero.ApplyAuthenticatedInitialState(new AuthenticatedCharacterData
            {
                CharacterId = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                CharacterName = "Coleção",
                BaseBattlePower = 1000,
                CurrentHealth = 900,
                MaxHealth = 1050,
                CollectedFighters = ["goku", "oolong", "bulma"],
                Inventory = new(20, 1,
                [
                    new ItemInstance(Guid.CreateVersion7(), ItemRegistry.TrainingGlovesId, 1, null, "hands"),
                    new ItemInstance(Guid.CreateVersion7(), ItemRegistry.KiBandId, 1, null, "accessory"),
                ]),
                MapId = WorldMaps.KameHouse,
            });
            hero.Position = bulma.Position + new Vector2(250, 0);
            Assert(!hero.TrySelectFighter("oolong", out _), "Troca à distância.");
            hero.Position = bulma.Position;
            Assert(!hero.TrySelectFighter("kame", out _) && !hero.TrySelectFighter("fake", out _),
                "Aceitou um lutador sem posse.");
            Assert(hero.TrySelectFighter("oolong", out _)
                && hero.MaxHealth == 1400
                && hero.CurrentHealth == 1250
                && hero.CurrentCombatStats.Attack == 880
                && hero.CurrentCombatStats.KiAttack == 990,
                "Troca ou equipamento incorreto.");
            hero.Health.CurrentHealth = 100;
            Assert(!hero.TrySelectFighter("goku", out _), "Troca ignorou dano acumulado.");
            hero.Health.CurrentHealth = 1250;
            Assert(hero.TrySelectFighter("bulma", out _)
                && hero.CurrentCombatStats.KiAttack == 1980
                && hero.CurrentHealth == 900
                && hero.BaseBattlePower == 1000
                && hero.TryCaptureAuthenticatedState(out var snapshot)
                && snapshot?.ActiveCharacterId == "bulma",
                "Falha ao trocar e capturar o estado do lutador.");

            // Loot table determinística
            Assert(EnemyLootTable.RollDrop("wolf", 0.01, 0.0) == ItemRegistry.WolfFangGlovesId
                && EnemyLootTable.RollDrop("bear_thief", 0.50, 0.0) == ItemRegistry.BearIronGauntletsId
                && EnemyLootTable.RollDrop("yamcha", 0.70, 0.9) == ItemRegistry.ScouterCharmId,
                "Tabela de loot divergiu.");

            GD.Print("[PASS] Loja do Mestre Kame");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static Player CreateHero(int peerId, string characterId, long power, Vector2 position)
    {
        Player hero = GD.Load<PackedScene>("res://scenes/Player.tscn").Instantiate<Player>();
        hero.Name = peerId.ToString();
        hero.OwnerPeerId = peerId;
        hero.CharacterId = characterId;
        hero.MaxHealth = (int)power;
        hero.BaseBattlePower = power;
        hero.MapId = WorldMaps.KameHouse;
        hero.Position = position;
        return hero;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
