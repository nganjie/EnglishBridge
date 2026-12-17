using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;

namespace EnglishBridge.Api.Services.Interfaces;

/// <summary>Inscription, connexion, renouvellement, profil et suppression du compte (spec comptes).</summary>
public interface IAccountService
{
    Task<ApiResponse<SessionResult>> RegisterAsync(RegisterRequest request, CancellationToken ct);

    Task<ApiResponse<SessionResult>> LoginAsync(LoginRequest request, CancellationToken ct);

    /// <summary>Renouvelle la session à partir du jeton de renouvellement (cookie).</summary>
    Task<ApiResponse<SessionResult>> RefreshAsync(string? refreshToken, CancellationToken ct);

    /// <summary>Révoque la lignée du jeton de renouvellement et change le tampon de sécurité.</summary>
    Task LogoutAsync(string? refreshToken, CancellationToken ct);

    Task<ApiResponse<ProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct);

    Task<ApiResponse<ProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct);

    /// <summary>Change le mot de passe ; les autres appareils sont déconnectés, celui-ci reçoit une nouvelle session.</summary>
    Task<ApiResponse<SessionResult>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, bool persistent, CancellationToken ct);

    Task<ApiResponse> DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken ct);
}

/// <summary>Session ouverte : la réponse au navigateur et le jeton de renouvellement à poser en cookie.</summary>
public sealed record SessionResult(SessionDto Session, IssuedRefreshToken RefreshToken);
