using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public ActorType ActorType
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user is null)
            {
                return ActorType.System;
            }

            return user.IsInRole(AuthPolicies.Ai) ? ActorType.Ai : ActorType.User;
        }
    }

    public Guid? ActorId
        => ActorType == ActorType.User && Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirst(AuthClaims.Subject)?.Value, out var id)
            ? id
            : null;

    public bool IsAdmin => ActorType == ActorType.User && httpContextAccessor.HttpContext!.User.IsInRole(AuthPolicies.Admin);
}
