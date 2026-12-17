namespace EnglishBridge.Api.Extensions;

public static class RateLimitPolicies
{
    /// <summary>Connexion et inscription : <see cref="AccountOptions.AuthAttemptsPerMinute"/> par minute et par adresse IP.</summary>
    public const string Authentication = "authentication";
}
