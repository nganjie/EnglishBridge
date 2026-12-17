using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Mcp.Extensions;

/// <summary>
/// En HTTP, chaque requête doit porter <c>Authorization: Bearer &lt;Mcp:AccessToken&gt;</c> ;
/// sinon 401 avec <c>WWW-Authenticate: Bearer</c> (spec serveur-mcp, M3).
/// </summary>
public sealed class AccessTokenMiddleware(RequestDelegate next, IOptions<McpAccessOptions> options)
{
    private const string BearerPrefix = "Bearer ";

    private readonly byte[] expected = Encoding.UTF8.GetBytes(options.Value.AccessToken ?? string.Empty);

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string? authorization = context.Request.Headers.Authorization;
        if (!IsValid(authorization))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.WWWAuthenticate = "Bearer realm=\"englishbridge-mcp\"";
            return;
        }

        await next(context);
    }

    private bool IsValid(string? authorization)
    {
        if (expected.Length == 0 || authorization is null || !authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Comparaison en temps constant : la durée ne révèle rien du jeton attendu.
        var presented = Encoding.UTF8.GetBytes(authorization[BearerPrefix.Length..].Trim());
        return CryptographicOperations.FixedTimeEquals(presented, expected);
    }
}
