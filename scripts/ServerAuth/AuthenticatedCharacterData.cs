using System;
using System.Collections.Generic;

public sealed class AuthenticatedCharacterData
{
    public Guid UserId { get; init; }
    public Guid CharacterId { get; init; }
    public string Username { get; init; } = string.Empty;
    public string CharacterName { get; init; } = string.Empty;
    public int Level { get; init; }
    public long Reset { get; init; }
    public long TotalXp { get; init; }
    public long BaseBattlePower { get; init; }
    public string ActiveCharacterId { get; set; } = CharacterRegistry.DefaultCharacterId;
    public IReadOnlyList<string> CompletedStages { get; init; } = [];
    public string[] CollectedFighters { get; init; } = [CharacterRegistry.DefaultCharacterId];
    public InventoryState Inventory { get; init; } = new();
    public int CurrentHealth { get; init; }
    public int MaxHealth { get; init; }
    public string MapId { get; init; } = string.Empty;
    public float PositionX { get; init; }
    public float PositionY { get; init; }
}
