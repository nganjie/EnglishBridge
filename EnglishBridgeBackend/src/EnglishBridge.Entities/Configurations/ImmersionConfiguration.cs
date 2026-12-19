using EnglishBridge.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

internal sealed class ImmersionResourceConfiguration : IEntityTypeConfiguration<ImmersionResource>
{
    public void Configure(EntityTypeBuilder<ImmersionResource> builder)
    {
        builder.ToTable("immersion_resources");
        builder.ConfigureContent();
        builder.Property(r => r.Level).HasConversion<string>();
        builder.Property(r => r.Kind).HasConversion<string>().HasMaxLength(10);
        builder.Property(r => r.Status).HasConversion<string>();
        builder.Property(r => r.Source).HasConversion<string>();
        builder.Property(r => r.Title).HasMaxLength(200);
        builder.Property(r => r.Url).HasMaxLength(500);
        builder.Property(r => r.SourceName).HasMaxLength(100);
        builder.Property(r => r.Summary).HasMaxLength(500);
        builder.Property(r => r.Text).HasMaxLength(6000);
        builder.HasOne(r => r.Theme).WithMany().HasForeignKey(r => r.ThemeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.ThemeId, r.Level });
    }
}

internal sealed class SavedWordConfiguration : IEntityTypeConfiguration<SavedWord>
{
    public void Configure(EntityTypeBuilder<SavedWord> builder)
    {
        builder.ToTable("saved_words");
        builder.Property(w => w.Word).HasMaxLength(60);
        builder.Property(w => w.NormalizedWord).HasMaxLength(60);
        builder.Property(w => w.Sentence).HasMaxLength(500);
        builder.HasIndex(w => new { w.UserId, w.NormalizedWord }).IsUnique();
        builder.HasIndex(w => w.NormalizedWord);
        builder.HasOne<User>().WithMany().HasForeignKey(w => w.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ImmersionResource>().WithMany().HasForeignKey(w => w.ResourceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Item>().WithMany().HasForeignKey(w => w.ItemId).OnDelete(DeleteBehavior.SetNull);
    }
}
