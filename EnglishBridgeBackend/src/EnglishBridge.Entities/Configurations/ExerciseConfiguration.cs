using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class ExerciseConfiguration : IEntityTypeConfiguration<Exercise>
{
    public void Configure(EntityTypeBuilder<Exercise> builder)
    {
        builder.ConfigureContent();
        builder.Property(e => e.Level).HasConversion<string>();
        builder.Property(e => e.ImageUrl).HasMaxLength(500);
        builder.Property(e => e.ImageCredit).HasMaxLength(200);
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(16);
        builder.Property(e => e.Direction).HasConversion<string>().HasMaxLength(8);
        builder.Property(e => e.Status).HasConversion<string>();
        builder.Property(e => e.Source).HasConversion<string>();

        // Tableaux PostgreSQL : gardés dans l'instantané du journal avec le reste de l'exercice.
        builder.Property(e => e.Choices).HasColumnType("text[]");
        builder.Property(e => e.Answers).HasColumnType("text[]");
        builder.Property(e => e.ItemIds).HasColumnType("uuid[]");
        builder.HasIndex(e => e.ItemIds).HasMethod("gin");

        builder.HasOne(e => e.Theme).WithMany(t => t.Exercises).HasForeignKey(e => e.ThemeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Lesson>().WithMany().HasForeignKey(e => e.LessonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.ThemeId, e.Level, e.Type, e.Prompt })
            .IsUnique()
            .HasFilter("deleted_at IS NULL")
            .HasDatabaseName("ix_exercises_theme_id_level_type_prompt");
    }
}
