namespace EnglishBridge.Api.Extensions;

/// <summary>Section « ConnectionStrings » ; la valeur vient de user-secrets en local et d'une variable d'environnement en production.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    public string Default { get; set; } = string.Empty;
}
