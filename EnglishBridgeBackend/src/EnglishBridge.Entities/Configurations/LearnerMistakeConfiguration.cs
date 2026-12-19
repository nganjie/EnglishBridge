using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class LearnerMistakeConfiguration : IEntityTypeConfiguration<LearnerMistake>
{
    public const int TextMaxLength = 200;
    public const int ExplanationMaxLength = 500;

    public void Configure(EntityTypeBuilder<LearnerMistake> builder)
    {
        builder.ToTable("learner_mistakes");
        builder.Property(m => m.Original).HasMaxLength(TextMaxLength);
        builder.Property(m => m.Correction).HasMaxLength(TextMaxLength);
        builder.Property(m => m.NormalizedOriginal).HasMaxLength(TextMaxLength);
        builder.Property(m => m.NormalizedCorrection).HasMaxLength(TextMaxLength);
        builder.Property(m => m.Explanation).HasMaxLength(ExplanationMaxLength);
        builder.Property(m => m.Category).HasConversion<string>().HasMaxLength(12);
        builder.Property(m => m.Source).HasConversion<string>().HasMaxLength(12);
        builder.HasIndex(m => new { m.UserId, m.NormalizedOriginal, m.NormalizedCorrection }).IsUnique();
        builder.HasIndex(m => new { m.NormalizedOriginal, m.NormalizedCorrection });
        builder.HasOne<User>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
