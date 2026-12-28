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
            Player hero = GD.Load<PackedScene>("res://scenes/Player.tscn").Instantiate<Player>();
            hero.Name = "2";
            hero.OwnerPeerId = 2;
            hero.CharacterId = "shop-test";
            hero.MaxHealth = 1810;
            hero.BaseBattlePower = 1810;
            hero.MapId = WorldMaps.KameHouse;
            players.AddChild(hero);
            hero.Position = merchant.Position;
            Assert(hero.NearKame && !hero.TryChangeGear(GearAction.Buy, 0, 0, out _),
                "Comprar exige conversar com o Mestre.");
            hero.Position += new Vector2(300, 0);
            Assert(!hero.NearKame, "Interação fora de alcance.");

            InventoryState bag = hero.Inventory;
            Assert(!bag.TryChange(GearAction.Buy, -1, 0, true, out _, out _)
                && !bag.TryChange(GearAction.Equip, 0, 0, true, out _, out _)
                && !bag.TryChange(GearAction.Buy, 1, 0, true, out _, out _), "Pedido inválido aceito.");
            Assert(bag.TryChange(GearAction.Buy, 0, 0, true, out bag, out _)
                && bag.Zeni == 20 && bag.OwnedItems == 1, "Preço ou compra incorreta.");
            bag = bag.Earn(300);
            Assert(!bag.TryChange(GearAction.Buy, 0, bag.Revision, true, out _, out _)
                && !bag.TryChange(GearAction.Equip, 0, 0, false, out _, out _), "Compra duplicada ou revisão antiga.");
            foreach (GearItem item in InventoryState.Catalog)
            {
                if (!bag.Owns(item))
                    Assert(bag.TryChange(GearAction.Buy, item.Id, bag.Revision, true, out bag, out _), "Compra");
                Assert(bag.TryChange(GearAction.Equip, item.Id, bag.Revision, false, out bag, out _), "Equipar");
            }
            var basic = hero.CurrentCombatStats;
            var active = InventoryState.Apply(basic, bag.EquippedItems);
            Assert(active.Attack > basic.Attack && active.Defense > basic.Defense
                && active.MaxHealth > basic.MaxHealth && bag.Zeni == 70, "Bônus ou saldo.");
            Assert(bag.TryChange(GearAction.Remove, 0, bag.Revision, false, out bag, out _)
                && InventoryState.Apply(basic, bag.EquippedItems).Attack == basic.Attack
                && bag.OwnedItems == 7, "Retirar deve preservar a posse.");
            var bulma = GD.Load<PackedScene>("res://scenes/Bulma.tscn").Instantiate<Node2D>();
            AddChild(bulma);
            bulma.Position = new Vector2(540, 642);
            hero.ApplyAuthenticatedInitialState(new AuthenticatedCharacterData
            {
                CharacterId = Guid.NewGuid(), UserId = Guid.NewGuid(), CharacterName = "Coleção",
                BaseBattlePower = 1000, CurrentHealth = 900, MaxHealth = 1050,
                CollectedFighters = ["goku", "oolong", "bulma"], Inventory = new(20, 1, 1, 1),
                MapId = WorldMaps.KameHouse
            });
            hero.Position = bulma.Position + new Vector2(250, 0);
            Assert(!hero.TrySelectFighter("oolong", out _), "Troca à distância.");
            hero.Position = bulma.Position;
            Assert(!hero.TrySelectFighter("kame", out _) && !hero.TrySelectFighter("fake", out _),
                "Aceitou um lutador sem posse.");
            Assert(hero.TrySelectFighter("oolong", out _) && hero.MaxHealth == 1400
                && hero.CurrentHealth == 1250 && hero.CurrentCombatStats.Attack == 880, "Troca ou equipamento incorreto.");
            hero.Health.CurrentHealth = 100;
            Assert(!hero.TrySelectFighter("goku", out _), "Troca ignorou dano acumulado.");
            hero.Health.CurrentHealth = 1250;
            Assert(hero.TrySelectFighter("bulma", out _) && hero.CurrentCombatStats.KiAttack == 1800
                && hero.CurrentHealth == 900 && hero.BaseBattlePower == 1000
                && hero.TryCaptureAuthenticatedState(out var snapshot) && snapshot?.ActiveCharacterId == "bulma",
                "Falha ao trocar e capturar o estado do lutador.");
            GD.Print("[PASS] Loja do Mestre Kame");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
