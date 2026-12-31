namespace GameBackend.Api.Entities;

public sealed class CharacterItem : IAuditableEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CharacterId { get; set; }
    public string DefinitionId { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public int? BagSlot { get; set; }
    public string? EquipSlot { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Character Character { get; set; } = null!;
}
