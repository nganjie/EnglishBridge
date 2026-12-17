using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;

namespace EnglishBridge.Api.Extensions;

/// <summary>Refuse (401) toute requête qui présente un jeton non reconnu, avant d'atteindre un contrôleur.</summary>
public sealed class AiTokenMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICurrentUserService currentUser)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(currentUser);

        if (currentUser.HasInvalidToken)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.WWWAuthenticate = "Bearer";
            await context.Response.WriteAsJsonAsync(ApiResponse.Fail(AuthErrorCodes.InvalidToken), context.RequestAborted);
            return;
        }

        await next(context);
    }
}
