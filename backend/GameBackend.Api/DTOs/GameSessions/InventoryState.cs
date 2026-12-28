namespace GameBackend.Api.DTOs.GameSessions;

public sealed record InventoryState(long Zeni, int OwnedItems, int EquippedItems, long Revision)
{
    // Slots 0..2: gloves, uniform and boots. Only the dedicated server writes these fields.
    public bool IsValid => Zeni >= 0 && Revision >= 0
        && OwnedItems is >= 0 and <= 7 && (EquippedItems & ~OwnedItems) == 0;
}
