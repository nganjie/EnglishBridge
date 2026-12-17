using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class ThemeConfiguration : IEntityTypeConfiguration<Theme>
{
    public void Configure(EntityTypeBuilder<Theme> builder)
    {
        builder.ConfigureContent();
        builder.HasOne(t => t.Domain).WithMany(d => d.Themes).HasForeignKey(t => t.DomainId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(t => new { t.DomainId, t.Name }).IsUnique().HasFilter("deleted_at IS NULL").HasDatabaseName("ix_themes_domain_id_name");
    }
}
