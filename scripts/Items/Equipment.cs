using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public sealed record ItemInstance(
    Guid Id,
    string DefinitionId,
    int Quantity = 1,
    int? BagSlot = null,
    string? EquipSlot = null)
{
    public bool IsEquipped => EquipSlot is not null;
    public bool IsInBag => BagSlot is not null;

    public bool IsValid
    {
        get
        {
            if (Id == Guid.Empty || !ItemRegistry.TryGet(DefinitionId, out ItemDefinition definition))
                return false;
            if (Quantity < 1 || Quantity > definition.MaxStack)
                return false;

            bool inBag = BagSlot is >= 0 and < InventoryState.BagCapacity && EquipSlot is null;
            bool equipped = BagSlot is null
                && Quantity == 1
                && definition.Slot is { } allowedSlot
                && ItemRegistry.TryParseSlot(EquipSlot, out var parsed)
                && parsed == allowedSlot;
            return inBag || equipped;
        }
    }
}

public sealed record InventoryState(
    long Zeni = 100,
    long Revision = 0,
    IReadOnlyList<ItemInstance>? Items = null)
{
    public const int BagCapacity = 20;
    public const string EmptySignature = "|||";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<ItemInstance> SafeItems => Items ?? [];

    public int BagUsedCount => SafeItems.Count(item => item.BagSlot is not null);

    public bool IsValid
    {
        get
        {
            if (Zeni < 0 || Revision < 0 || SafeItems.Count > BagCapacity + ItemRegistry.EquipSlotOrder.Length)
                return false;

            var ids = new HashSet<Guid>();
            var bagSlots = new HashSet<int>();
            var equipSlots = new HashSet<string>(StringComparer.Ordinal);
            foreach (ItemInstance item in SafeItems)
            {
                if (item is null || !item.IsValid || !ids.Add(item.Id))
                    return false;
                if (item.BagSlot is { } bagSlot && !bagSlots.Add(bagSlot))
                    return false;
                if (item.EquipSlot is { } equipSlot && !equipSlots.Add(equipSlot))
                    return false;
            }
            return true;
        }
    }

    public string EquippedSignature
    {
        get
        {
            string[] parts = new string[ItemRegistry.EquipSlotOrder.Length];
            for (int i = 0; i < ItemRegistry.EquipSlotOrder.Length; i++)
            {
                string key = ItemRegistry.ToSlotKey(ItemRegistry.EquipSlotOrder[i]);
                ItemInstance? equipped = SafeItems.FirstOrDefault(
                    item => string.Equals(item.EquipSlot, key, StringComparison.Ordinal));
                parts[i] = equipped?.DefinitionId ?? string.Empty;
            }
            return string.Join('|', parts);
        }
    }

    public static string BuildSignature(
        string? hands = null,
        string? body = null,
        string? feet = null,
        string? accessory = null) =>
        string.Join('|',
            hands?.Trim() ?? string.Empty,
            body?.Trim() ?? string.Empty,
            feet?.Trim() ?? string.Empty,
            accessory?.Trim() ?? string.Empty);

    public ItemInstance? GetBagItem(int slot) =>
        SafeItems.FirstOrDefault(item => item.BagSlot == slot);

    public ItemInstance? GetEquippedItem(EquipSlot slot)
    {
        string key = ItemRegistry.ToSlotKey(slot);
        return SafeItems.FirstOrDefault(item => string.Equals(item.EquipSlot, key, StringComparison.Ordinal));
    }

    public ItemInstance? FindItem(Guid id) =>
        SafeItems.FirstOrDefault(item => item.Id == id);

    public int FindFirstFreeBagSlot()
    {
        var used = new HashSet<int>();
        foreach (ItemInstance item in SafeItems)
        {
            if (item.BagSlot is { } slot)
                used.Add(slot);
        }
        for (int i = 0; i < BagCapacity; i++)
        {
            if (!used.Contains(i))
                return i;
        }
        return -1;
    }

    public InventoryState Earn(long amount) =>
        amount <= 0 || Revision == long.MaxValue ? this : this with
        {
            Zeni = Zeni > long.MaxValue - amount ? long.MaxValue : Zeni + amount,
            Revision = Revision + 1,
        };

    public bool TryAddItem(ItemInstance instance, out InventoryState next, out string message)
    {
        next = this;
        if (!IsValid || Revision == long.MaxValue)
        {
            message = "Inventário inválido.";
            return false;
        }
        if (instance is null || instance.Id == Guid.Empty
            || !ItemRegistry.TryGet(instance.DefinitionId, out var definition)
            || instance.Quantity < 1 || instance.Quantity > definition.MaxStack)
        {
            message = "Item inválido.";
            return false;
        }
        if (SafeItems.Any(existing => existing.Id == instance.Id))
        {
            message = "Este item já está na sua mochila.";
            return false;
        }
        int freeSlot = FindFirstFreeBagSlot();
        if (freeSlot < 0)
        {
            message = "A mochila está cheia (20/20).";
            return false;
        }

        var updated = new List<ItemInstance>(SafeItems)
        {
            instance with { BagSlot = freeSlot, EquipSlot = null }
        };
        next = this with { Items = updated, Revision = Revision + 1 };
        message = $"Você recebeu: {definition.Name}.";
        return true;
    }

    public bool TryBuy(
        string definitionId,
        long revision,
        bool nearKame,
        Guid newInstanceId,
        out InventoryState next,
        out string message)
    {
        next = this;
        if (!IsValid || Revision == long.MaxValue || newInstanceId == Guid.Empty)
        {
            message = "Pedido inválido.";
            return false;
        }
        if (revision != Revision)
        {
            message = "A mochila mudou. Confira os itens e tente de novo.";
            return false;
        }
        if (!nearKame)
        {
            message = "Fale com o Mestre Kame na ilha.";
            return false;
        }
        if (!ItemRegistry.TryGet(definitionId, out var definition) || definition.ShopPrice is not { } price || price <= 0)
        {
            message = "Este item não está à venda.";
            return false;
        }
        if (Zeni < price)
        {
            message = $"Faltam {price - Zeni} Zeni.";
            return false;
        }
        if (SafeItems.Any(existing => existing.Id == newInstanceId))
        {
            message = "Identificador de item duplicado.";
            return false;
        }
        int freeSlot = FindFirstFreeBagSlot();
        if (freeSlot < 0)
        {
            message = "A mochila está cheia (20/20).";
            return false;
        }

        var updated = new List<ItemInstance>(SafeItems)
        {
            new(newInstanceId, definition.Id, Quantity: 1, BagSlot: freeSlot, EquipSlot: null)
        };
        next = this with
        {
            Zeni = Zeni - price,
            Items = updated,
            Revision = Revision + 1,
        };
        message = $"Compra concluída: {definition.Name} na mochila.";
        return true;
    }

    public bool TryEquip(
        Guid instanceId,
        long revision,
        out InventoryState next,
        out string message)
    {
        next = this;
        if (!ValidateMutation(instanceId, revision, out ItemInstance? target, out ItemDefinition? definition, out message))
            return false;
        if (definition!.Slot is not { } equipSlot)
        {
            message = "Este item não pode ser equipado.";
            return false;
        }
        if (target!.BagSlot is not { } originBagSlot)
        {
            message = "Este item já está equipado.";
            return false;
        }

        string slotKey = ItemRegistry.ToSlotKey(equipSlot);
        var updated = new List<ItemInstance>(SafeItems.Count);
        bool swapped = false;
        foreach (ItemInstance item in SafeItems)
        {
            if (item.Id == target.Id)
            {
                updated.Add(item with { BagSlot = null, EquipSlot = slotKey });
            }
            else if (string.Equals(item.EquipSlot, slotKey, StringComparison.Ordinal))
            {
                updated.Add(item with { BagSlot = originBagSlot, EquipSlot = null });
                swapped = true;
            }
            else
            {
                updated.Add(item);
            }
        }

        next = this with { Items = updated, Revision = Revision + 1 };
        message = swapped
            ? $"{definition.Name} equipado no lugar da peça anterior."
            : $"{definition.Name} equipado em todos os lutadores.";
        return true;
    }

    public bool TryUnequip(
        Guid instanceId,
        long revision,
        out InventoryState next,
        out string message)
    {
        next = this;
        if (!ValidateMutation(instanceId, revision, out ItemInstance? target, out ItemDefinition? definition, out message))
            return false;
        if (target!.EquipSlot is null)
        {
            message = "Este item já está na mochila.";
            return false;
        }
        int freeSlot = FindFirstFreeBagSlot();
        if (freeSlot < 0)
        {
            message = "Libere um espaço na mochila antes de desequipar.";
            return false;
        }

        var updated = new List<ItemInstance>(SafeItems.Count);
        foreach (ItemInstance item in SafeItems)
        {
            updated.Add(item.Id == target.Id
                ? item with { BagSlot = freeSlot, EquipSlot = null }
                : item);
        }

        next = this with { Items = updated, Revision = Revision + 1 };
        message = $"{definition!.Name} guardado na mochila.";
        return true;
    }

    public bool TryDrop(
        Guid instanceId,
        long revision,
        out InventoryState next,
        out ItemInstance? dropped,
        out string message)
    {
        next = this;
        dropped = null;
        if (!ValidateMutation(instanceId, revision, out ItemInstance? target, out ItemDefinition? definition, out message))
            return false;
        if (!definition!.IsDroppable)
        {
            message = "Este item não pode ser jogado no chão.";
            return false;
        }

        var updated = SafeItems.Where(item => item.Id != target!.Id).ToList();
        dropped = target! with { BagSlot = null, EquipSlot = null };
        next = this with { Items = updated, Revision = Revision + 1 };
        message = $"{definition.Name} foi jogado no chão.";
        return true;
    }

    private bool ValidateMutation(
        Guid instanceId,
        long revision,
        out ItemInstance? target,
        out ItemDefinition? definition,
        out string message)
    {
        target = null;
        definition = null;
        if (!IsValid || Revision == long.MaxValue || instanceId == Guid.Empty)
        {
            message = "Pedido inválido.";
            return false;
        }
        if (revision != Revision)
        {
            message = "A mochila mudou. Confira os itens e tente de novo.";
            return false;
        }
        target = FindItem(instanceId);
        if (target is null)
        {
            message = "Item não encontrado na sua mochila.";
            return false;
        }
        if (!ItemRegistry.TryGet(target.DefinitionId, out definition))
        {
            message = "Definição de item inválida.";
            return false;
        }
        message = string.Empty;
        return true;
    }

    public static ItemDefinition? EquippedFor(string? equippedSignature, GearStat stat)
    {
        if (string.IsNullOrEmpty(equippedSignature))
            return null;
        string[] parts = equippedSignature.Split('|');
        for (int i = 0; i < parts.Length && i < ItemRegistry.EquipSlotOrder.Length; i++)
        {
            if (ItemRegistry.TryGet(parts[i], out var definition) && definition.Stat == stat)
                return definition;
        }
        return null;
    }

    public static CombatStats Apply(CombatStats stats, string? equippedSignature) => stats with
    {
        Attack = Boost(stats.Attack, EquippedFor(equippedSignature, GearStat.Attack)),
        Defense = Boost(stats.Defense, EquippedFor(equippedSignature, GearStat.Defense)),
        MaxHealth = Boost(stats.MaxHealth, EquippedFor(equippedSignature, GearStat.MaxHealth)),
        KiAttack = Boost(stats.KiAttack, EquippedFor(equippedSignature, GearStat.KiAttack)),
    };

    private static long Boost(long value, ItemDefinition? item) => item is null ? value :
        (long)Math.Min(long.MaxValue, decimal.Floor(value * (100m + item.Percent) / 100m));

    public string Serialize() => JsonSerializer.Serialize(this, JsonOptions);

    public static bool TryDeserialize(string? json, out InventoryState state)
    {
        state = new();
        if (string.IsNullOrWhiteSpace(json))
            return false;
        try
        {
            var parsed = JsonSerializer.Deserialize<InventoryState>(json, JsonOptions);
            if (parsed is null || !parsed.IsValid)
                return false;
            state = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
