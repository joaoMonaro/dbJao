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
                "goku", stages, "bear_thief_01", 4300, 610, CancellationToken.None);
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
            Assert.Equal(150, reloaded.TotalXp);
            Assert.Equal(1, reloaded.Level);
            Assert.Equal(110, reloaded.BaseBattlePower);
            Assert.Equal(104, reloaded.CurrentHealth);
            Assert.Equal("bear_thief_01", reloaded.MapId);
            Assert.Equal("bear_thief", Assert.Single(reloaded.CompletedStages).StageId);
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
