using System.Text.Json;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishBridge.Entities.Configurations;

/// <summary>Réglages communs aux entités de contenu : filtre de suppression logique, xmin, jsonb.</summary>
internal static class ContentEntityConfiguration
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private static readonly ValueComparer<List<BilingualText>> BilingualListComparer = new(
        (a, b) => a == null ? b == null : b != null && a.SequenceEqual(b),
        list => list.Aggregate(0, (hash, text) => HashCode.Combine(hash, text.GetHashCode())),
        list => list.ToList());

    public static void ConfigureContent<T>(this EntityTypeBuilder<T> builder)
        where T : ContentEntity
    {
        builder.HasQueryFilter(e => e.DeletedAt == null);
        builder.Property(e => e.Version).IsRowVersion();
    }

    public static PropertyBuilder<List<BilingualText>> IsBilingualJson(this PropertyBuilder<List<BilingualText>> property)
        => property
            .HasColumnType("jsonb")
            .HasConversion(
                list => JsonSerializer.Serialize(list, JsonOptions),
                json => JsonSerializer.Deserialize<List<BilingualText>>(json, JsonOptions) ?? new List<BilingualText>(),
                BilingualListComparer);
}
