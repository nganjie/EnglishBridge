namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Origines autorisées à appeler l'API (<c>Cors:Origins</c>), normalisées : espaces et <c>/</c> final retirés,
/// car le navigateur envoie l'origine sans barre finale.
/// </summary>
public static class CorsOrigins
{
    public static string[] Read(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return (configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Where(origin => origin.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
