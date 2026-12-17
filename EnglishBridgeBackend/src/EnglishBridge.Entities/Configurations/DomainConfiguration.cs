using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class DomainConfiguration : IEntityTypeConfiguration<Domain>
{
    public void Configure(EntityTypeBuilder<Domain> builder)
    {
        builder.ConfigureContent();
        builder.HasIndex(d => d.Name).IsUnique().HasFilter("deleted_at IS NULL").HasDatabaseName("ix_domains_name");
    }
}
