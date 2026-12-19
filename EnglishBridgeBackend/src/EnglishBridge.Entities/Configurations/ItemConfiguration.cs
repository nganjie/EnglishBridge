using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ConfigureContent();
        builder.Property(i => i.Level).HasConversion<string>();
        builder.Property(i => i.Type).HasConversion<string>();
        builder.Property(i => i.Status).HasConversion<string>();
        builder.Property(i => i.Source).HasConversion<string>();
        builder.Property(i => i.Examples).IsBilingualJson();
        builder.Property(i => i.ImageUrl).HasMaxLength(500);
        builder.Property(i => i.ImageCredit).HasMaxLength(200);
        builder.HasOne(i => i.Theme).WithMany(t => t.Items).HasForeignKey(i => i.ThemeId).OnDelete(DeleteBehavior.Restrict);

        // Règle anti-doublon : un élément est unique dans son thème (docs/DATABASE.md).
        builder.HasIndex(i => new { i.ThemeId, i.NormalizedEnglish, i.Type })
            .IsUnique()
            .HasFilter("deleted_at IS NULL")
            .HasDatabaseName("ix_items_theme_id_normalized_english_type");
        builder.HasIndex(i => new { i.ThemeId, i.Level });
    }
}
