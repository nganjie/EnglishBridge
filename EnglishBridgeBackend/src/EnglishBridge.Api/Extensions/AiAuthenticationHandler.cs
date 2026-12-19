using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Reconnaît le jeton partagé avec le serveur MCP (<c>Ai:Token</c>). Le schéma JWT lui confie la requête
/// quand l'en-tête porte exactement ce jeton (<see cref="IsAiRequest"/>).
/// </summary>
public sealed class AiAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<AiOptions> aiOptions,
    IPlatformSettingsService platformSettings) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Ai";

    private const string BearerPrefix = "Bearer ";

    private const string DisabledKey = "EnglishBridge.AiDisabled";

    public static bool IsAiRequest(HttpContext context, string? expected)
    {
        ArgumentNullException.ThrowIfNull(context);

        string? authorization = context.Request.Headers.Authorization;
        if (string.IsNullOrEmpty(expected) || authorization is null || !authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Comparaison en temps constant : la durée ne révèle rien du jeton attendu.
        var presented = Encoding.UTF8.GetBytes(authorization[BearerPrefix.Length..].Trim());
        return CryptographicOperations.FixedTimeEquals(presented, Encoding.UTF8.GetBytes(expected));
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!IsAiRequest(Context, aiOptions.Value.Token))
        {
            return AuthenticateResult.NoResult();
        }

        // Accès coupé depuis l'administration (spec acces-ia) : le jeton reste valable mais n'ouvre plus rien.
        if (!await platformSettings.IsAiAccessEnabledAsync(Context.RequestAborted))
        {
            Context.Items[DisabledKey] = true;
            return AuthenticateResult.Fail("AI access disabled");
        }

        var identity = new ClaimsIdentity([new Claim(AuthClaims.Role, AuthPolicies.Ai)], SchemeName, AuthClaims.Name, AuthClaims.Role);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        => Context.Items.ContainsKey(DisabledKey)
            ? AuthResponses.WriteAsync(Response, StatusCodes.Status403Forbidden, AuthErrorCodes.AiDisabled)
            : AuthResponses.WriteAsync(Response, StatusCodes.Status401Unauthorized, AuthErrorCodes.InvalidToken);

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
        => AuthResponses.WriteAsync(Response, StatusCodes.Status403Forbidden, AuthErrorCodes.Forbidden);
}

/// <summary>Noms des revendications du jeton d'accès, sans la traduction en URI de .NET.</summary>
public static class AuthClaims
{
    public const string Subject = "sub";

    public const string Name = "name";

    public const string Role = "role";

    public const string Stamp = "stamp";
}
