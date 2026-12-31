namespace GameBackend.Api.DTOs.GameSessions;

public sealed record InventoryItemState(
    Guid Id,
    string DefinitionId,
    int Quantity,
    int? BagSlot,
    string? EquipSlot)
{
    public bool IsValid =>
        Id != Guid.Empty
        && IsValidDefinitionId(DefinitionId)
        && Quantity >= 1
        && ((BagSlot is >= 0 and < InventoryState.BagCapacity && EquipSlot is null)
            || (BagSlot is null && Quantity == 1 && IsValidEquipSlot(EquipSlot)));

    private static bool IsValidDefinitionId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64)
            return false;

        foreach (char character in id)
        {
            if (!(character is >= 'a' and <= 'z'
                || character is >= '0' and <= '9'
                || character == '_'))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsValidEquipSlot(string? slot) =>
        slot is "hands" or "body" or "feet" or "accessory";
}

public sealed record InventoryState(
    long Zeni,
    long Revision,
    IReadOnlyList<InventoryItemState>? Items = null)
{
    public const int BagCapacity = 20;
    public const int EquipSlotCount = 4;

    public IReadOnlyList<InventoryItemState> SafeItems => Items ?? [];

    public bool IsValid
    {
        get
        {
            if (Zeni < 0 || Revision < 0 || SafeItems.Count > BagCapacity + EquipSlotCount)
                return false;

            HashSet<Guid> ids = [];
            HashSet<int> bagSlots = [];
            HashSet<string> equipSlots = new(StringComparer.Ordinal);
            foreach (InventoryItemState item in SafeItems)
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
}
