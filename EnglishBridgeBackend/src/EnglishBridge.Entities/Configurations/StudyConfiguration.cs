using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class ReviewCardConfiguration : IEntityTypeConfiguration<ReviewCard>
{
    public void Configure(EntityTypeBuilder<ReviewCard> builder)
    {
        builder.ToTable("review_cards");
        builder.Property(c => c.Skill).HasConversion<string>().HasMaxLength(16);
        builder.Property(c => c.State).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(c => new { c.UserId, c.ItemId, c.Skill }).IsUnique();
        builder.HasIndex(c => new { c.UserId, c.Due });

        // Deux réponses simultanées à la même carte : la seconde échoue (study.card_not_due).
        builder.Property(c => c.Reps).IsConcurrencyToken();

        // Supprimer son compte efface sa progression ; un élément n'est jamais supprimé physiquement.
        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.Item).WithMany().HasForeignKey(c => c.ItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ReviewLogConfiguration : IEntityTypeConfiguration<ReviewLog>
{
    public void Configure(EntityTypeBuilder<ReviewLog> builder)
    {
        builder.ToTable("review_logs");
        builder.Property(l => l.Rating).HasConversion<string>().HasMaxLength(8);
        builder.Property(l => l.StateBefore).HasConversion<string>().HasMaxLength(16);
        builder.Property(l => l.Origin).HasConversion<string>().HasMaxLength(8).HasDefaultValue(Models.Study.ReviewOrigin.Session).HasSentinel(Models.Study.ReviewOrigin.Session);
        builder.HasIndex(l => new { l.CardId, l.ReviewedAt });
        builder.HasOne<ReviewCard>().WithMany().HasForeignKey(l => l.CardId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class LearningFocusConfiguration : IEntityTypeConfiguration<LearningFocus>
{
    public void Configure(EntityTypeBuilder<LearningFocus> builder)
    {
        builder.ToTable("learning_focus");
        builder.HasKey(f => f.UserId);
        builder.Property(f => f.Level).HasConversion<string>().HasMaxLength(2);
        builder.HasOne<User>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Theme>().WithMany().HasForeignKey(f => f.ThemeId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TestResultConfiguration : IEntityTypeConfiguration<TestResult>
{
    public void Configure(EntityTypeBuilder<TestResult> builder)
    {
        builder.ToTable("test_results");
        builder.Property(r => r.Kind).HasConversion<string>().HasMaxLength(16);
        builder.Property(r => r.Level).HasConversion<string>().HasMaxLength(2);
        builder.Property(r => r.Questions).IsJson();
        builder.Property(r => r.Answers).IsJson();
        builder.HasIndex(r => new { r.UserId, r.Kind, r.ThemeId, r.Level });
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Theme>().WithMany().HasForeignKey(r => r.ThemeId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class LessonViewConfiguration : IEntityTypeConfiguration<LessonView>
{
    public void Configure(EntityTypeBuilder<LessonView> builder)
    {
        builder.ToTable("lesson_views");
        builder.HasKey(v => new { v.UserId, v.LessonId });
        builder.HasOne<User>().WithMany().HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Lesson>().WithMany().HasForeignKey(v => v.LessonId).OnDelete(DeleteBehavior.Cascade);
    }
}
