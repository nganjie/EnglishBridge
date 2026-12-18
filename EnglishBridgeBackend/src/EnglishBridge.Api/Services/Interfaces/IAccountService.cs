using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Inscription, connexion, renouvellement, profil et suppression du compte (spec comptes).</summary>
public interface IAccountService
{
    Task<ApiResponse<SessionDto>> RegisterAsync(RegisterRequest request, CancellationToken ct);

    Task<ApiResponse<SessionDto>> LoginAsync(LoginRequest request, CancellationToken ct);

    /// <summary>Nouveau jeton d'accès pour le compte connecté (renouvellement avec le jeton encore valable).</summary>
    Task<ApiResponse<SessionDto>> RefreshAsync(Guid userId, CancellationToken ct);

    /// <summary>Change le tampon de sécurité : les jetons déjà émis pour ce compte sont refusés.</summary>
    Task LogoutAsync(Guid userId, CancellationToken ct);

    Task<ApiResponse<ProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct);

    Task<ApiResponse<ProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct);

    /// <summary>Change le mot de passe ; les autres appareils sont déconnectés, celui-ci reçoit un nouveau jeton.</summary>
    Task<ApiResponse<SessionDto>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct);

    Task<ApiResponse> DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken ct);
}
