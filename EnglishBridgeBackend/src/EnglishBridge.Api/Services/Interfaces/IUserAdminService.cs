using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Gestion des comptes depuis l'administration (C10).</summary>
public interface IUserAdminService
{
    Task<ApiResponse<PaginatedResponse<UserSummaryDto>>> ListAsync(UserQuery query, CancellationToken ct);

    /// <summary>Donne ou retire le rôle Admin. Refusé sur soi-même et pour le dernier admin actif.</summary>
    Task<ApiResponse<UserSummaryDto>> SetAdminAsync(Guid actorId, Guid userId, bool isAdmin, CancellationToken ct);

    /// <summary>Désactive (révoque ses sessions) ou réactive un compte. Refusé sur soi-même et pour le dernier admin actif.</summary>
    Task<ApiResponse<UserSummaryDto>> SetDisabledAsync(Guid actorId, Guid userId, bool isDisabled, CancellationToken ct);

    /// <summary>Remplace le mot de passe par un mot de passe temporaire, à changer à la prochaine connexion.</summary>
    Task<ApiResponse<TemporaryPasswordDto>> ResetPasswordAsync(Guid actorId, Guid userId, CancellationToken ct);
}
