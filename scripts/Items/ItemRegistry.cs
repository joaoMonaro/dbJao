using System;
using System.Collections.Generic;
using System.Linq;

public enum GearAction { Talk, OpenBag, Buy, Equip, Remove, Drop }

public enum GearStat { Attack, Defense, MaxHealth, KiAttack }

public enum ItemCategory { Equipment, Consumable, Material }

public enum EquipSlot { Hands, Body, Feet, Accessory }

public sealed record ItemDefinition(
    string Id,
    string Name,
    string Description,
    ItemCategory Category,
    EquipSlot? Slot,
    GearStat Stat,
    int Percent,
    int? ShopPrice,
    int MaxStack,
    bool IsDroppable,
    int IconTile,
    string AccentHex)
{
    public string StatDisplayName => Stat switch
    {
        GearStat.Attack => "ataque físico",
        GearStat.Defense => "defesa",
        GearStat.MaxHealth => "vida máxima",
        GearStat.KiAttack => "ataque de Ki",
        _ => "atributo"
    };

    public string Bonus => $"+{Percent}% {StatDisplayName}";

    public string SlotDisplayName => Slot switch
    {
        EquipSlot.Hands => "Mãos",
        EquipSlot.Body => "Corpo",
        EquipSlot.Feet => "Pés",
        EquipSlot.Accessory => "Acessório",
        _ => "Item"
    };
}

public static class ItemRegistry
{
    public const string TrainingGlovesId = "training_gloves";
    public const string TurtleGiId = "turtle_gi";
    public const string TravelBootsId = "travel_boots";
    public const string KiBandId = "ki_band";
    public const string WolfFangGlovesId = "wolf_fang_gloves";
    public const string BoarHideVestId = "boar_hide_vest";
    public const string BearIronGauntletsId = "bear_iron_gauntlets";
    public const string OolongSilkRobeId = "oolong_silk_robe";
    public const string DesertWindBootsId = "desert_wind_boots";
    public const string ScouterCharmId = "scouter_charm";

    public static readonly EquipSlot[] EquipSlotOrder =
    [
        EquipSlot.Hands,
        EquipSlot.Body,
        EquipSlot.Feet,
        EquipSlot.Accessory,
    ];

    private static readonly ItemDefinition[] Catalog =
    [
        new(TrainingGlovesId, "Luvas de treino",
            "Bandagens leves que fortalecem cada soco.",
            ItemCategory.Equipment, EquipSlot.Hands, GearStat.Attack, 10,
            ShopPrice: 80, MaxStack: 1, IsDroppable: true, IconTile: 0, AccentHex: "ffd166"),
        new(TurtleGiId, "Gi da Tartaruga",
            "Uniforme clássico da escola do Mestre Kame.",
            ItemCategory.Equipment, EquipSlot.Body, GearStat.Defense, 10,
            ShopPrice: 140, MaxStack: 1, IsDroppable: true, IconTile: 1, AccentHex: "ff9f43"),
        new(TravelBootsId, "Botas de viagem",
            "Calçado reforçado para longas trilhas.",
            ItemCategory.Equipment, EquipSlot.Feet, GearStat.MaxHealth, 20,
            ShopPrice: 110, MaxStack: 1, IsDroppable: true, IconTile: 2, AccentHex: "67e6c9"),
        new(KiBandId, "Faixa de Ki",
            "Tecido sintonizado que amplia rajadas de energia.",
            ItemCategory.Equipment, EquipSlot.Accessory, GearStat.KiAttack, 10,
            ShopPrice: 120, MaxStack: 1, IsDroppable: true, IconTile: -1, AccentHex: "51d8ff"),
        new(WolfFangGlovesId, "Luvas Presa de Lobo",
            "Forjadas com presas da matilha da estrada.",
            ItemCategory.Equipment, EquipSlot.Hands, GearStat.Attack, 14,
            ShopPrice: null, MaxStack: 1, IsDroppable: true, IconTile: 0, AccentHex: "ff8b6a"),
        new(BoarHideVestId, "Colete de Javali",
            "Proteção firme feita com couro dos campos.",
            ItemCategory.Equipment, EquipSlot.Body, GearStat.Defense, 14,
            ShopPrice: null, MaxStack: 1, IsDroppable: true, IconTile: 1, AccentHex: "d6a2e8"),
        new(BearIronGauntletsId, "Manoplas do Bear Thief",
            "Manoplas pesadas saqueadas do chefe da estrada.",
            ItemCategory.Equipment, EquipSlot.Hands, GearStat.Attack, 18,
            ShopPrice: null, MaxStack: 1, IsDroppable: true, IconTile: 0, AccentHex: "ff6b6b"),
        new(OolongSilkRobeId, "Túnica de Oolong",
            "Veste resistente obtida na vila do chefe Oolong.",
            ItemCategory.Equipment, EquipSlot.Body, GearStat.Defense, 18,
            ShopPrice: null, MaxStack: 1, IsDroppable: true, IconTile: 1, AccentHex: "ff81ac"),
        new(DesertWindBootsId, "Botas do Deserto",
            "Botas ágeis do bando de Yamcha para aguentar o calor.",
            ItemCategory.Equipment, EquipSlot.Feet, GearStat.MaxHealth, 28,
            ShopPrice: null, MaxStack: 1, IsDroppable: true, IconTile: 2, AccentHex: "f4dd73"),
        new(ScouterCharmId, "Amuleto do Radar",
            "Relíquia rara que concentra a energia de Ki.",
            ItemCategory.Equipment, EquipSlot.Accessory, GearStat.KiAttack, 18,
            ShopPrice: null, MaxStack: 1, IsDroppable: true, IconTile: -1, AccentHex: "74eeff"),
    ];

    private static readonly Dictionary<string, ItemDefinition> ById =
        Catalog.ToDictionary(item => item.Id, StringComparer.Ordinal);

    public static IReadOnlyList<ItemDefinition> All { get; } = Array.AsReadOnly(Catalog);

    public static IReadOnlyList<ItemDefinition> ShopCatalog { get; } =
        Array.AsReadOnly(Catalog.Where(item => item.ShopPrice is > 0).ToArray());

    public static bool Contains(string? id) =>
        !string.IsNullOrWhiteSpace(id) && ById.ContainsKey(id.Trim());

    public static bool TryGet(string? id, out ItemDefinition definition)
    {
        if (!string.IsNullOrWhiteSpace(id) && ById.TryGetValue(id.Trim(), out var found))
        {
            definition = found;
            return true;
        }
        definition = null!;
        return false;
    }

    public static ItemDefinition Get(string id) =>
        TryGet(id, out var definition)
            ? definition
            : throw new KeyNotFoundException($"Item desconhecido: '{id}'.");

    public static string ToSlotKey(EquipSlot slot) => slot switch
    {
        EquipSlot.Hands => "hands",
        EquipSlot.Body => "body",
        EquipSlot.Feet => "feet",
        EquipSlot.Accessory => "accessory",
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot inválido.")
    };

    public static bool TryParseSlot(string? key, out EquipSlot slot)
    {
        switch (key?.Trim().ToLowerInvariant())
        {
            case "hands":
                slot = EquipSlot.Hands;
                return true;
            case "body":
                slot = EquipSlot.Body;
                return true;
            case "feet":
                slot = EquipSlot.Feet;
                return true;
            case "accessory":
                slot = EquipSlot.Accessory;
                return true;
            default:
                slot = default;
                return false;
        }
    }

    public static string SlotLabel(EquipSlot slot) => slot switch
    {
        EquipSlot.Hands => "Mãos",
        EquipSlot.Body => "Corpo",
        EquipSlot.Feet => "Pés",
        EquipSlot.Accessory => "Acessório",
        _ => "Slot"
    };
}
