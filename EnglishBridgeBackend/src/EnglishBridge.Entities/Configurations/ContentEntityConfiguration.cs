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
        builder.Property(e => e.RejectionReason).HasMaxLength(500);
    }

    /// <summary>Valeur stockée en jsonb ; comparée par sa forme sérialisée pour le suivi des modifications.</summary>
    public static PropertyBuilder<T> IsJson<T>(this PropertyBuilder<T> property)
        where T : class, new()
        => property
            .HasColumnType("jsonb")
            .HasConversion(
                value => JsonSerializer.Serialize(value, JsonOptions),
                json => JsonSerializer.Deserialize<T>(json, JsonOptions) ?? new T(),
                new ValueComparer<T>(
                    (a, b) => JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions),
                    value => JsonSerializer.Serialize(value, JsonOptions).GetHashCode(StringComparison.Ordinal),
                    value => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions)!));

    /// <summary>Comme <see cref="IsJson{T}"/>, pour un enregistrement sans constructeur vide (jamais null en base).</summary>
    public static PropertyBuilder<T> IsJsonRecord<T>(this PropertyBuilder<T> property)
        where T : class
        => property
            .HasColumnType("jsonb")
            .HasConversion(
                value => JsonSerializer.Serialize(value, JsonOptions),
                json => JsonSerializer.Deserialize<T>(json, JsonOptions)!,
                new ValueComparer<T>(
                    (a, b) => JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions),
                    value => JsonSerializer.Serialize(value, JsonOptions).GetHashCode(StringComparison.Ordinal),
                    value => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions)!));

    public static PropertyBuilder<List<BilingualText>> IsBilingualJson(this PropertyBuilder<List<BilingualText>> property)
        => property
            .HasColumnType("jsonb")
            .HasConversion(
                list => JsonSerializer.Serialize(list, JsonOptions),
                json => JsonSerializer.Deserialize<List<BilingualText>>(json, JsonOptions) ?? new List<BilingualText>(),
                BilingualListComparer);
}
