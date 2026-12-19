using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class WritingConfiguration : IEntityTypeConfiguration<Writing>
{
    public void Configure(EntityTypeBuilder<Writing> builder)
    {
        builder.ToTable("writings");
        builder.Property(w => w.PromptId).HasMaxLength(40);
        builder.Property(w => w.Topic).HasMaxLength(200);
        builder.Property(w => w.Text).HasMaxLength(4000);
        builder.Property(w => w.Correction).IsJsonRecord();
        builder.HasIndex(w => new { w.UserId, w.CreatedAt });
        builder.HasOne<User>().WithMany().HasForeignKey(w => w.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
