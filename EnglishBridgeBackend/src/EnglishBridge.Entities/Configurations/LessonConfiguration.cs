using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> builder)
    {
        builder.ConfigureContent();
        builder.Property(l => l.Level).HasConversion<string>();
        builder.Property(l => l.ImageUrl).HasMaxLength(500);
        builder.Property(l => l.ImageCredit).HasMaxLength(200);
        builder.Property(l => l.Status).HasConversion<string>();
        builder.Property(l => l.Source).HasConversion<string>();
        builder.Property(l => l.Examples).IsBilingualJson();
        builder.Property(l => l.Pitfalls).IsBilingualJson();
        builder.HasOne(l => l.Theme).WithMany(t => t.Lessons).HasForeignKey(l => l.ThemeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(l => new { l.ThemeId, l.Level, l.Title })
            .IsUnique()
            .HasFilter("deleted_at IS NULL")
            .HasDatabaseName("ix_lessons_theme_id_level_title");
    }
}
