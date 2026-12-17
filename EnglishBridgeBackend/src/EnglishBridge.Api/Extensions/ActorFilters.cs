using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EnglishBridge.Api.Extensions;

/// <summary>Réserve un contrôleur à un type d'acteur ; tout autre reçoit 403 <c>auth.forbidden</c>.</summary>
public abstract class ActorOnlyAttribute(ActorType allowed) : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();
        if (currentUser.ActorType != allowed)
        {
            context.Result = new ObjectResult(ApiResponse.Fail(AuthErrorCodes.Forbidden))
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}

/// <summary>Routes <c>/api/ai/*</c> : réservées au serveur MCP.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AiOnlyAttribute() : ActorOnlyAttribute(ActorType.Ai);

/// <summary>Routes <c>/api/admin/*</c> : réservées au propriétaire, refusées à l'IA.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class OwnerOnlyAttribute() : ActorOnlyAttribute(ActorType.User);
