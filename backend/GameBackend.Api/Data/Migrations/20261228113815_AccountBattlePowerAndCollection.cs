using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameBackend.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountBattlePowerAndCollection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "BaseBattlePower",
                table: "users",
                type: "bigint",
                nullable: false,
                defaultValue: 10L);

            migrationBuilder.AddColumn<string[]>(
                name: "CollectedFighters",
                table: "users",
                type: "text[]",
                nullable: false,
                defaultValueSql: "ARRAY['goku']::text[]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_base_battle_power",
                table: "users",
                sql: "\"BaseBattlePower\" >= 10");

            // EF runs the copy and schema additions inside one migration transaction.
            migrationBuilder.Sql("""
                LOCK TABLE characters IN SHARE ROW EXCLUSIVE MODE;
                WITH accounts AS (
                    SELECT "UserId", MAX("BaseBattlePower") AS power,
                        array_agg(DISTINCT fighter ORDER BY fighter) AS fighters
                    FROM characters
                    CROSS JOIN LATERAL unnest("CollectedFighters" || ARRAY['goku']::text[]) AS fighter
                    GROUP BY "UserId"
                )
                UPDATE users u
                SET "BaseBattlePower" = accounts.power,
                    "CollectedFighters" = accounts.fighters
                FROM accounts WHERE u."Id" = accounts."UserId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_base_battle_power",
                table: "users");

            migrationBuilder.Sql("""
                UPDATE characters c SET "BaseBattlePower" = GREATEST(u."BaseBattlePower", c."BaseBattlePower"),
                    "CollectedFighters" = ARRAY(SELECT DISTINCT id FROM unnest(u."CollectedFighters" || c."CollectedFighters") id)
                FROM users u WHERE u."Id" = c."UserId";
                """);

            migrationBuilder.DropColumn(
                name: "BaseBattlePower",
                table: "users");

            migrationBuilder.DropColumn(
                name: "CollectedFighters",
                table: "users");
        }
    }
}
