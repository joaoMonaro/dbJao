using GameBackend.Api.Data;
using GameBackend.Api.Entities;
using GameBackend.Api.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace GameBackend.Api.Tests;

public sealed class CharacterRepositoryPostgresTests
{
    [PostgresFact]
    public async Task DisconnectSaveWithRetriesPersistsXpAndStagesAtomically()
    {
        string connection = Environment.GetEnvironmentVariable("DBJAO_TEST_POSTGRES")!;
        Assert.StartsWith("dbjao_test", new NpgsqlConnectionStringBuilder(connection).Database);
        var options = new DbContextOptionsBuilder<GameDbContext>()
            .UseNpgsql(connection, pg => pg.EnableRetryOnFailure()).Options;
        await using var db = new GameDbContext(options);
        await db.Database.MigrateAsync();

        string suffix = Guid.NewGuid().ToString("N")[..12];
        User user = new() { Username = suffix, Email = $"{suffix}@example.com", PasswordHash = "test" };
        Character hero = new() { Name = "Smoke", User = user };
        db.Characters.Add(hero);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repository = new CharacterRepository(db);
        Task<bool> Save(Guid owner, long xp, params string[] stages) =>
            repository.UpdateStateAsync(hero.Id, owner, 104, 110, 1, 0, xp, 110,
                "goku", stages, "bear_thief_01", 4300, 610, null, CancellationToken.None);
        try
        {
            Assert.True(await Save(user.Id, 125));
            Assert.True(await Save(user.Id, 150, "bear_thief"));
            Assert.True(await Save(user.Id, 150, "bear_thief"));
            Assert.False(await Save(Guid.NewGuid(), 175, "wrong_user"));
            Assert.False(await Save(user.Id, 100, "stale"));

            // The stage constraint fails after the character update. Both must roll back.
            await Assert.ThrowsAsync<PostgresException>(() => Save(user.Id, 175, " "));
            await using var fresh = new GameDbContext(options);
            var reloaded = await new CharacterRepository(fresh)
                .GetByIdForUserAsync(hero.Id, user.Id, CancellationToken.None);
            Assert.NotNull(reloaded);
            Assert.Equal<string>(["goku"], reloaded.CollectedFighters);
            reloaded.CollectedFighters = ["goku", "oolong"];
            fresh.Attach(reloaded).Property(c => c.CollectedFighters).IsModified = true;
            await fresh.SaveChangesAsync();
            Assert.Equal(100, reloaded.Zeni);
            Assert.Equal(150, reloaded.TotalXp);
            Assert.Equal(1, reloaded.Level);
            Assert.Equal(110, reloaded.BaseBattlePower);
            Assert.Equal(110, reloaded.User.BaseBattlePower);
            Assert.Equal(104, reloaded.CurrentHealth);
            Assert.Equal("bear_thief_01", reloaded.MapId);
            Assert.Equal("bear_thief", Assert.Single(reloaded.CompletedStages).StageId);

            Task<bool> SavePurchase(long revision, long zeni, int owned, int equipped) =>
                repository.UpdateStateAsync(hero.Id, user.Id, 104, 110, 1, 0, 150, 110,
                    "goku", [], "kame_house", 1030, 650,
                    new(zeni, owned, equipped, revision), CancellationToken.None);
            Assert.True(await SavePurchase(1, 20, 1, 1));
            Assert.True(await SavePurchase(1, 20, 1, 1));
            Assert.False(await SavePurchase(0, 100, 0, 0));
            Assert.False(await SavePurchase(1, 100, 0, 0));
            Assert.True(await SavePurchase(2, 20, 1, 0));
            db.ChangeTracker.Clear();
            Character equippedHero = await db.Characters.SingleAsync(c => c.Id == hero.Id);
            Assert.Equal<string>(["goku", "oolong"], equippedHero.CollectedFighters);
            Assert.Equal(20, equippedHero.Zeni);
            Assert.Equal(1, equippedHero.OwnedItems);
            Assert.Equal(0, equippedHero.EquippedItems);
            Assert.Equal(2, equippedHero.InventoryRevision);

            Character sibling = new() { Name = "Sibling", UserId = user.Id };
            await repository.AddAsync(sibling, CancellationToken.None);
            Assert.Equal(110, sibling.User.BaseBattlePower);
            Task<bool> Switch(string id, long power) =>
                repository.UpdateStateAsync(sibling.Id, user.Id, 50, 154, 0, 0, 0, power,
                    id, [], "kame_house", 700, 500, null, CancellationToken.None);
            Assert.False(await Switch("oolong", 210));
            Assert.False(await Switch("goku", 10));
            await db.Users.Where(row => row.Id == user.Id)
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.CollectedFighters, new[] { "goku", "oolong" }));
            Assert.True(await Switch("oolong", 210));
            Assert.False(await Save(user.Id, 175));
            var saves = await repository.GetAllByUserIdAsync(user.Id, CancellationToken.None);
            Assert.All(saves, save => Assert.Equal(210, save.User.BaseBattlePower));
            Assert.Equal("oolong", saves.Single(c => c.Id == sibling.Id).ActiveCharacterId);
            Assert.Equal("goku", saves.Single(c => c.Id == hero.Id).ActiveCharacterId);
            Assert.Equal(150, saves.Single(c => c.Id == hero.Id).TotalXp);
        }
        finally
        {
            await db.Users.Where(row => row.Id == user.Id).ExecuteDeleteAsync();
        }
    }

    private sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DBJAO_TEST_POSTGRES")))
                Skip = "Defina DBJAO_TEST_POSTGRES para o PostgreSQL de teste isolado.";
        }
    }
}
