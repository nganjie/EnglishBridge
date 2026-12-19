using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations");
        builder.Property(c => c.ScenarioId).HasMaxLength(40);
        builder.Property(c => c.Level).HasConversion<string>().HasMaxLength(2);
        builder.Property(c => c.Messages).IsJsonRecord();
        builder.HasIndex(c => new { c.UserId, c.UpdatedAt });
        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
