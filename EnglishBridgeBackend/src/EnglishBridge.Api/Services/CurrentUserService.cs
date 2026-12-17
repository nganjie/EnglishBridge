using System.Security.Cryptography;
using System.Text;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    /// <summary>Identifiant fixe du propriétaire, en attendant les comptes utilisateur.</summary>
    public static readonly Guid OwnerId = Guid.Parse("00000000-0000-7000-8000-000000000001");

    private const string BearerPrefix = "Bearer ";

    public CurrentUserService(IHttpContextAccessor httpContextAccessor, IOptions<AiOptions> aiOptions)
    {
        ArgumentNullException.ThrowIfNull(httpContextAccessor);
        ArgumentNullException.ThrowIfNull(aiOptions);

        var context = httpContextAccessor.HttpContext;
        if (context is null)
        {
            ActorType = ActorType.System;
            return;
        }

        string? authorization = context.Request.Headers.Authorization;
        if (string.IsNullOrEmpty(authorization))
        {
            ActorType = ActorType.User;
            ActorId = OwnerId;
            return;
        }

        if (IsAiToken(authorization, aiOptions.Value.Token))
        {
            ActorType = ActorType.Ai;
            return;
        }

        // Jeton présent mais inconnu : la requête sera refusée par AiTokenMiddleware.
        ActorType = ActorType.User;
        HasInvalidToken = true;
    }

    public ActorType ActorType { get; }

    public Guid? ActorId { get; }

    public bool HasInvalidToken { get; }

    private static bool IsAiToken(string authorization, string? expected)
    {
        if (string.IsNullOrEmpty(expected) || !authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Comparaison en temps constant : la durée ne révèle rien du jeton attendu.
        var presented = Encoding.UTF8.GetBytes(authorization[BearerPrefix.Length..].Trim());
        return CryptographicOperations.FixedTimeEquals(presented, Encoding.UTF8.GetBytes(expected));
    }
}
