using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameBackend.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceBitmaskWithCharacterItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "character_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CharacterId = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    BagSlot = table.Column<int>(type: "integer", nullable: true),
                    EquipSlot = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_character_items", x => x.Id);
                    table.CheckConstraint("ck_character_items_bag_slot", "\"BagSlot\" IS NULL OR (\"BagSlot\" >= 0 AND \"BagSlot\" < 20)");
                    table.CheckConstraint("ck_character_items_definition_id", "length(btrim(\"DefinitionId\")) > 0");
                    table.CheckConstraint("ck_character_items_equip_slot", "\"EquipSlot\" IS NULL OR \"EquipSlot\" IN ('hands', 'body', 'feet', 'accessory')");
                    table.CheckConstraint("ck_character_items_location", "(\"BagSlot\" IS NOT NULL AND \"EquipSlot\" IS NULL) OR (\"BagSlot\" IS NULL AND \"EquipSlot\" IS NOT NULL)");
                    table.CheckConstraint("ck_character_items_quantity", "\"Quantity\" >= 1");
                    table.ForeignKey(
                        name: "FK_character_items_characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UX_character_items_character_bag_slot",
                table: "character_items",
                columns: new[] { "CharacterId", "BagSlot" },
                unique: true,
                filter: "\"BagSlot\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_character_items_character_equip_slot",
                table: "character_items",
                columns: new[] { "CharacterId", "EquipSlot" },
                unique: true,
                filter: "\"EquipSlot\" IS NOT NULL");

            migrationBuilder.Sql("""
                INSERT INTO character_items ("Id", "CharacterId", "DefinitionId", "Quantity", "BagSlot", "EquipSlot", "CreatedAt", "UpdatedAt")
                SELECT
                    gen_random_uuid(),
                    mapped."CharacterId",
                    mapped."DefinitionId",
                    1,
                    CASE
                        WHEN mapped."IsEquipped" THEN NULL
                        ELSE (row_number() OVER (
                            PARTITION BY mapped."CharacterId", mapped."IsEquipped"
                            ORDER BY mapped."BitIdx"
                        ) - 1)::integer
                    END,
                    CASE WHEN mapped."IsEquipped" THEN mapped."SlotKey" ELSE NULL END,
                    now(),
                    now()
                FROM (
                    SELECT
                        c."Id" AS "CharacterId",
                        m.bit_idx AS "BitIdx",
                        m.def_id AS "DefinitionId",
                        m.slot_key AS "SlotKey",
                        (c."EquippedItems" & (1 << m.bit_idx)) <> 0 AS "IsEquipped"
                    FROM characters c
                    CROSS JOIN (VALUES
                        (0, 'training_gloves', 'hands'),
                        (1, 'turtle_gi', 'body'),
                        (2, 'travel_boots', 'feet')
                    ) AS m(bit_idx, def_id, slot_key)
                    WHERE (c."OwnedItems" & (1 << m.bit_idx)) <> 0
                ) AS mapped;
                """);

            migrationBuilder.DropColumn(
                name: "EquippedItems",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "OwnedItems",
                table: "characters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EquippedItems",
                table: "characters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OwnedItems",
                table: "characters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                WITH bits AS (
                    SELECT
                        "CharacterId",
                        COALESCE(bit_or(
                            CASE "DefinitionId"
                                WHEN 'training_gloves' THEN 1
                                WHEN 'turtle_gi' THEN 2
                                WHEN 'travel_boots' THEN 4
                                ELSE 0
                            END
                        ), 0) AS owned_mask,
                        COALESCE(bit_or(
                            CASE
                                WHEN "EquipSlot" IS NOT NULL AND "DefinitionId" = 'training_gloves' THEN 1
                                WHEN "EquipSlot" IS NOT NULL AND "DefinitionId" = 'turtle_gi' THEN 2
                                WHEN "EquipSlot" IS NOT NULL AND "DefinitionId" = 'travel_boots' THEN 4
                                ELSE 0
                            END
                        ), 0) AS equipped_mask
                    FROM character_items
                    GROUP BY "CharacterId"
                )
                UPDATE characters c
                SET
                    "OwnedItems" = bits.owned_mask,
                    "EquippedItems" = bits.equipped_mask
                FROM bits
                WHERE c."Id" = bits."CharacterId";
                """);

            migrationBuilder.DropTable(
                name: "character_items");
        }
    }
}
