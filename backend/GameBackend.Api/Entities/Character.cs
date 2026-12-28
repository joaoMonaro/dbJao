namespace GameBackend.Api.Entities;

public sealed class Character : IAuditableEntity
{
    public const string DefaultActiveCharacterId = "goku";

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }
    public long Reset { get; set; }
    public long TotalXp { get; set; }
    public long BaseBattlePower { get; set; } = 10;
    public string[] CollectedFighters { get; set; } = [DefaultActiveCharacterId];
    public string ActiveCharacterId { get; set; } = DefaultActiveCharacterId;
    public long Zeni { get; set; } = 100;
    public int OwnedItems { get; set; }
    public int EquippedItems { get; set; }
    public long InventoryRevision { get; set; }
    public int CurrentHealth { get; set; } = 10;
    public int MaxHealth { get; set; } = 10;
    public string MapId { get; set; } = "kame_house";
    public float PositionX { get; set; }
    public float PositionY { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public User User { get; set; } = null!;
    public ICollection<GameSession> GameSessions { get; set; } = [];
    public ICollection<CharacterCompletedStage> CompletedStages { get; set; } = [];
}
