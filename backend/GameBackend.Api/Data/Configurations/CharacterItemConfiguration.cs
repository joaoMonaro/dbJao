using GameBackend.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameBackend.Api.Data.Configurations;

public sealed class CharacterItemConfiguration : IEntityTypeConfiguration<CharacterItem>
{
    public void Configure(EntityTypeBuilder<CharacterItem> builder)
    {
        builder.ToTable("character_items");
        builder.HasKey(item => item.Id);

        builder.Property(item => item.DefinitionId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(item => item.Quantity)
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(item => item.BagSlot);

        builder.Property(item => item.EquipSlot)
            .HasMaxLength(32);

        builder.Property(item => item.CreatedAt).IsRequired();
        builder.Property(item => item.UpdatedAt).IsRequired();

        builder.HasOne(item => item.Character)
            .WithMany(character => character.Items)
            .HasForeignKey(item => item.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(item => new { item.CharacterId, item.BagSlot })
            .HasDatabaseName("UX_character_items_character_bag_slot")
            .IsUnique()
            .HasFilter("\"BagSlot\" IS NOT NULL");

        builder.HasIndex(item => new { item.CharacterId, item.EquipSlot })
            .HasDatabaseName("UX_character_items_character_equip_slot")
            .IsUnique()
            .HasFilter("\"EquipSlot\" IS NOT NULL");

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_character_items_definition_id",
                "length(btrim(\"DefinitionId\")) > 0");
            table.HasCheckConstraint(
                "ck_character_items_quantity",
                "\"Quantity\" >= 1");
            table.HasCheckConstraint(
                "ck_character_items_bag_slot",
                "\"BagSlot\" IS NULL OR (\"BagSlot\" >= 0 AND \"BagSlot\" < 20)");
            table.HasCheckConstraint(
                "ck_character_items_equip_slot",
                "\"EquipSlot\" IS NULL OR \"EquipSlot\" IN ('hands', 'body', 'feet', 'accessory')");
            table.HasCheckConstraint(
                "ck_character_items_location",
                "(\"BagSlot\" IS NOT NULL AND \"EquipSlot\" IS NULL) "
                + "OR (\"BagSlot\" IS NULL AND \"EquipSlot\" IS NOT NULL)");
        });
    }
}
