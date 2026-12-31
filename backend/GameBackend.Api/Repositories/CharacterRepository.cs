using GameBackend.Api.DTOs.GameSessions;
using GameBackend.Api.Data;
using GameBackend.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Repositories;

public sealed class CharacterRepository(GameDbContext dbContext) : ICharacterRepository
{
    public async Task<IReadOnlyList<Character>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        return await dbContext.Characters
            .AsNoTracking()
            .Include(character => character.User)
            .Include(character => character.CompletedStages)
            .Include(character => character.Items)
            .Where(character => character.UserId == userId)
            .OrderBy(character => character.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<Character?> GetByIdForUserAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        return dbContext.Characters
            .AsNoTracking()
            .Include(character => character.User)
            .Include(character => character.CompletedStages)
            .Include(character => character.Items)
            .SingleOrDefaultAsync(
                character => character.Id == id && character.UserId == userId,
                cancellationToken
            );
    }

    public Task<int> CountByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return dbContext.Characters.CountAsync(
            character => character.UserId == userId,
            cancellationToken
        );
    }

    public Task<bool> NameExistsForUserAsync(
        Guid userId,
        string name,
        CancellationToken cancellationToken
    )
    {
        return dbContext.Characters.AnyAsync(
            character => character.UserId == userId && character.Name == name,
            cancellationToken
        );
    }

    public async Task AddAsync(Character character, CancellationToken cancellationToken)
    {
        character.User = await dbContext.Users.SingleAsync(user => user.Id == character.UserId, cancellationToken);
        character.BaseBattlePower = character.User.BaseBattlePower;
        character.MaxHealth = (int)Math.Min(int.MaxValue, character.User.BaseBattlePower);
        character.CurrentHealth = character.MaxHealth;
        dbContext.Characters.Add(character);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateStateAsync(
        Guid characterId,
        Guid userId,
        int currentHealth,
        int maxHealth,
        int level,
        long reset,
        long totalXp,
        long baseBattlePower,
        string activeCharacterId,
        IReadOnlyCollection<string> completedStages,
        string mapId,
        float positionX,
        float positionY,
        InventoryState? inventory,
        CancellationToken cancellationToken)
    {
        long revision = inventory?.Revision ?? 0;
        long zeni = inventory?.Zeni ?? 0;
        InventoryItemState[] incomingItems = inventory?.SafeItems
            .OrderBy(item => item.Id)
            .ToArray() ?? [];

        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
            // Account and slot are saved atomically. A stale peer cannot lower account power.
            int accountRows = await dbContext.Users
                .Where(user => user.Id == userId && user.BaseBattlePower <= baseBattlePower
                    && user.CollectedFighters.Contains(activeCharacterId))
                .ExecuteUpdateAsync(update => update.SetProperty(user => user.BaseBattlePower, baseBattlePower), ct);
            if (accountRows != 1)
                return false;

            bool replaceItems = false;
            if (inventory is not null)
            {
                var currentMeta = await dbContext.Characters
                    .AsNoTracking()
                    .Where(character => character.Id == characterId && character.UserId == userId)
                    .Select(character => new { character.InventoryRevision, character.Zeni })
                    .SingleOrDefaultAsync(ct);
                if (currentMeta is null || currentMeta.InventoryRevision > revision)
                {
                    await transaction.RollbackAsync(ct);
                    return false;
                }

                if (currentMeta.InventoryRevision == revision)
                {
                    if (currentMeta.Zeni != zeni)
                    {
                        await transaction.RollbackAsync(ct);
                        return false;
                    }

                    InventoryItemState[] existingItems = await dbContext.CharacterItems
                        .AsNoTracking()
                        .Where(item => item.CharacterId == characterId)
                        .OrderBy(item => item.Id)
                        .Select(item => new InventoryItemState(
                            item.Id,
                            item.DefinitionId,
                            item.Quantity,
                            item.BagSlot,
                            item.EquipSlot))
                        .ToArrayAsync(ct);
                    if (!existingItems.SequenceEqual(incomingItems))
                    {
                        await transaction.RollbackAsync(ct);
                        return false;
                    }
                }
                else
                {
                    replaceItems = true;
                }
            }

            int affectedRows = await dbContext.Characters
                .Where(character =>
                    character.Id == characterId
                    && character.UserId == userId
                    && currentHealth <= maxHealth
                    && character.TotalXp <= totalXp
                    && character.BaseBattlePower <= baseBattlePower
                    && (inventory == null || character.InventoryRevision < revision
                        || (character.InventoryRevision == revision && character.Zeni == zeni)))
                .ExecuteUpdateAsync(
                    updates => updates
                        .SetProperty(character => character.CurrentHealth, currentHealth)
                        .SetProperty(character => character.MaxHealth, maxHealth)
                        .SetProperty(character => character.Level, level)
                        .SetProperty(character => character.Reset, reset)
                        .SetProperty(character => character.TotalXp, totalXp)
                        .SetProperty(character => character.BaseBattlePower, baseBattlePower)
                        .SetProperty(character => character.ActiveCharacterId, activeCharacterId)
                        .SetProperty(character => character.Zeni,
                            character => inventory == null ? character.Zeni : zeni)
                        .SetProperty(character => character.InventoryRevision,
                            character => inventory == null ? character.InventoryRevision : revision)
                        .SetProperty(character => character.MapId, mapId)
                        .SetProperty(character => character.PositionX, positionX)
                        .SetProperty(character => character.PositionY, positionY)
                        .SetProperty(character => character.UpdatedAt, DateTimeOffset.UtcNow),
                    ct);

            if (affectedRows != 1)
            {
                await transaction.RollbackAsync(ct);
                return false;
            }

            if (replaceItems)
            {
                await dbContext.CharacterItems
                    .Where(item => item.CharacterId == characterId)
                    .ExecuteDeleteAsync(ct);

                if (incomingItems.Length > 0)
                {
                    dbContext.CharacterItems.AddRange(incomingItems.Select(item => new CharacterItem
                    {
                        Id = item.Id,
                        CharacterId = characterId,
                        DefinitionId = item.DefinitionId,
                        Quantity = item.Quantity,
                        BagSlot = item.BagSlot,
                        EquipSlot = item.EquipSlot,
                    }));
                    await dbContext.SaveChangesAsync(ct);
                    dbContext.ChangeTracker.Clear();
                }
            }

            // Replaying the transaction must not track or duplicate stage completions.
            if (completedStages.Count > 0)
            {
                string[] stageIds = completedStages.ToArray();
                await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO character_completed_stages ("CharacterId", "StageId", "CompletedAt")
                    SELECT {characterId}, stage_id, {DateTimeOffset.UtcNow}
                    FROM unnest({stageIds}) AS stages(stage_id)
                    ON CONFLICT ("CharacterId", "StageId") DO NOTHING
                    """, ct);
            }

            await transaction.CommitAsync(ct);
            return true;
        }, cancellationToken);
    }
}
