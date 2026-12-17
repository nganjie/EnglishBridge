using EnglishBridge.Models.Content;

namespace EnglishBridge.Models.Accounts;

public sealed record RegisterRequest(string Email, string DisplayName, string Password, CefrLevel StartingLevel = CefrLevel.A1);

public sealed record LoginRequest(string Email, string Password, bool RememberMe = true);

public sealed record UpdateProfileRequest(string DisplayName, CefrLevel StartingLevel);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record DeleteAccountRequest(string Password);

/// <summary>Profil de l'utilisateur connecté.</summary>
public sealed record ProfileDto(
    Guid Id,
    string Email,
    string DisplayName,
    CefrLevel StartingLevel,
    IReadOnlyList<string> Roles,
    bool MustChangePassword);

/// <summary>Réponse d'une connexion, d'une inscription ou d'un renouvellement.</summary>
public sealed record SessionDto(string AccessToken, DateTimeOffset ExpiresAt, ProfileDto Profile);

/// <summary>Compte vu depuis l'administration.</summary>
public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsAdmin,
    bool IsDisabled,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt);

public sealed record UserQuery(string? Q = null, int Offset = 0, int Limit = 25);

public sealed record SetAdminRequest(bool IsAdmin);

public sealed record SetDisabledRequest(bool IsDisabled);

public sealed record TemporaryPasswordDto(string TemporaryPassword);
