namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Proxy frontal (section « ReverseProxy ») : réseaux dont l'API croit les en-têtes
/// <c>X-Forwarded-For</c> et <c>X-Forwarded-Proto</c>. Par défaut, la boucle locale et les
/// réseaux privés, par lesquels le Nginx de l'hôte atteint le conteneur.
/// </summary>
public sealed class ReverseProxyOptions
{
    public const string SectionName = "ReverseProxy";

    public static readonly IReadOnlyList<string> DefaultKnownNetworks =
        ["127.0.0.0/8", "::1/128", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16"];

    /// <summary>Réseaux de confiance en notation CIDR ; vide pour garder <see cref="DefaultKnownNetworks"/>.</summary>
    public IList<string> KnownNetworks { get; } = [];
}
