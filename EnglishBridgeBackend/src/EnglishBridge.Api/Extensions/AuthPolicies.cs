namespace EnglishBridge.Api.Extensions;

/// <summary>Politiques d'autorisation (spec comptes, C5). Les noms sont aussi ceux des rôles portés par le jeton.</summary>
public static class AuthPolicies
{
    /// <summary>Compte connecté : consultation et apprentissage.</summary>
    public const string Learner = "Learner";

    /// <summary>Administration : routes <c>/api/admin/*</c>.</summary>
    public const string Admin = "Admin";

    /// <summary>Serveur MCP : routes <c>/api/ai/*</c>.</summary>
    public const string Ai = "Ai";
}
