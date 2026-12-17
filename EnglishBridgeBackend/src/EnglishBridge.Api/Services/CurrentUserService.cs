using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Api.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    /// <summary>Identifiant fixe du propriétaire, en attendant les comptes utilisateur.</summary>
    public static readonly Guid OwnerId = Guid.Parse("00000000-0000-7000-8000-000000000001");

    public ActorType ActorType => httpContextAccessor.HttpContext is null ? ActorType.System : ActorType.User;

    public Guid? ActorId => httpContextAccessor.HttpContext is null ? null : OwnerId;
}
