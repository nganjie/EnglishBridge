using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class AccountService(
    EnglishBridgeDataContext db,
    UserManager<User> users,
    ITokenService tokens,
    IAdminBootstrapService admins,
    ISessionValidationService sessions,
    TimeProvider clock) : IAccountService
{
    private const int DisplayNameMaxLength = 60;

    public async Task<ApiResponse<SessionResult>> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var email = request.Email?.Trim() ?? string.Empty;
        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length is 0 or > DisplayNameMaxLength)
        {
            return ApiResponse<SessionResult>.Fail(AccountErrorCodes.InvalidDisplayName);
        }

        if (await users.FindByEmailAsync(email) is not null)
        {
            return ApiResponse<SessionResult>.Fail(AccountErrorCodes.EmailTaken);
        }

        var user = new User
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            StartingLevel = request.StartingLevel,
            CreatedAt = clock.GetUtcNow(),
            LastLoginAt = clock.GetUtcNow(),
        };
        var created = await users.CreateAsync(user, request.Password ?? string.Empty);
        if (!created.Succeeded)
        {
            return ApiResponse<SessionResult>.Fail(ErrorFor(created), Describe(created));
        }

        await users.AddToRoleAsync(user, Role.Learner);
        await admins.PromoteIfConfiguredAsync(user, ct);
        return ApiResponse<SessionResult>.Ok(await OpenSessionAsync(user, persistent: true, familyId: null, ct));
    }

    public async Task<ApiResponse<SessionResult>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? string.Empty);
        if (user is null)
        {
            return ApiResponse<SessionResult>.Fail(AccountErrorCodes.InvalidCredentials);
        }

        if (await users.IsLockedOutAsync(user))
        {
            return ApiResponse<SessionResult>.Fail(AccountErrorCodes.Locked);
        }

        if (!await users.CheckPasswordAsync(user, request.Password ?? string.Empty))
        {
            await users.AccessFailedAsync(user);
            return ApiResponse<SessionResult>.Fail(
                await users.IsLockedOutAsync(user) ? AccountErrorCodes.Locked : AccountErrorCodes.InvalidCredentials);
        }

        if (user.IsDisabled)
        {
            return ApiResponse<SessionResult>.Fail(AccountErrorCodes.Disabled);
        }

        await users.ResetAccessFailedCountAsync(user);
        user.LastLoginAt = clock.GetUtcNow();
        await users.UpdateAsync(user);
        return ApiResponse<SessionResult>.Ok(await OpenSessionAsync(user, request.RememberMe, familyId: null, ct));
    }

    public async Task<ApiResponse<SessionResult>> RefreshAsync(string? refreshToken, CancellationToken ct)
    {
        var rotated = await tokens.RotateAsync(refreshToken ?? string.Empty, ct);
        if (!rotated.Succeeded)
        {
            return ApiResponse<SessionResult>.Fail(AccountErrorCodes.InvalidRefreshToken);
        }

        var user = await users.FindByIdAsync(rotated.UserId!.Value.ToString());
        if (user is null || user.IsDisabled)
        {
            await tokens.RevokeAllAsync(rotated.UserId.Value, ct);
            return ApiResponse<SessionResult>.Fail(user is null ? AccountErrorCodes.InvalidRefreshToken : AccountErrorCodes.Disabled);
        }

        var roles = await RolesAsync(user);
        var access = tokens.CreateAccessToken(user, roles);
        return ApiResponse<SessionResult>.Ok(new SessionResult(new SessionDto(access.Token, access.ExpiresAt, ToProfile(user, roles)), rotated.Token!));
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(refreshToken))
        {
            await tokens.RevokeFamilyAsync(refreshToken, ct);
        }
    }

    public async Task<ApiResponse<ProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null
            ? ApiResponse<ProfileDto>.Fail(AccountErrorCodes.NotFound)
            : ApiResponse<ProfileDto>.Ok(ToProfile(user, await RolesAsync(user)));
    }

    public async Task<ApiResponse<ProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ApiResponse<ProfileDto>.Fail(AccountErrorCodes.NotFound);
        }

        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length is 0 or > DisplayNameMaxLength)
        {
            return ApiResponse<ProfileDto>.Fail(AccountErrorCodes.InvalidDisplayName);
        }

        user.DisplayName = displayName;
        user.StartingLevel = request.StartingLevel;
        await users.UpdateAsync(user);
        return ApiResponse<ProfileDto>.Ok(ToProfile(user, await RolesAsync(user)));
    }

    public async Task<ApiResponse<SessionResult>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, bool persistent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ApiResponse<SessionResult>.Fail(AccountErrorCodes.NotFound);
        }

        var changed = await users.ChangePasswordAsync(user, request.CurrentPassword ?? string.Empty, request.NewPassword ?? string.Empty);
        if (!changed.Succeeded)
        {
            return ApiResponse<SessionResult>.Fail(ErrorFor(changed), Describe(changed));
        }

        // ChangePasswordAsync a changé le tampon de sécurité : les jetons d'accès en cours ne passent plus.
        user.MustChangePassword = false;
        await users.UpdateAsync(user);
        await tokens.RevokeAllAsync(user.Id, ct);
        sessions.Forget(user.Id);
        return ApiResponse<SessionResult>.Ok(await OpenSessionAsync(user, persistent, familyId: null, ct));
    }

    public async Task<ApiResponse> DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ApiResponse.Fail(AccountErrorCodes.NotFound);
        }

        if (!await users.CheckPasswordAsync(user, request.Password ?? string.Empty))
        {
            return ApiResponse.Fail(AccountErrorCodes.InvalidCredentials);
        }

        if (await users.IsInRoleAsync(user, Role.Admin) && (await users.GetUsersInRoleAsync(Role.Admin)).Count(u => !u.IsDisabled) <= 1)
        {
            return ApiResponse.Fail(AccountErrorCodes.LastAdmin);
        }

        // Le journal garde la trace des écritures, sans l'auteur (spec comptes, C9).
        await db.AuditLog.Where(e => e.ActorId == user.Id).ExecuteUpdateAsync(s => s.SetProperty(e => e.ActorId, (Guid?)null), ct);
        await users.DeleteAsync(user);
        sessions.Forget(user.Id);
        return ApiResponse.Ok();
    }

    private async Task<SessionResult> OpenSessionAsync(User user, bool persistent, Guid? familyId, CancellationToken ct)
    {
        var roles = await RolesAsync(user);
        var access = tokens.CreateAccessToken(user, roles);
        var refresh = await tokens.IssueRefreshTokenAsync(user.Id, persistent, familyId, ct);
        return new SessionResult(new SessionDto(access.Token, access.ExpiresAt, ToProfile(user, roles)), refresh);
    }

    private async Task<IReadOnlyList<string>> RolesAsync(User user) => [.. (await users.GetRolesAsync(user)).Order(StringComparer.Ordinal)];

    private static ProfileDto ToProfile(User user, IReadOnlyList<string> roles)
        => new(user.Id, user.Email ?? string.Empty, user.DisplayName, user.StartingLevel, roles, user.MustChangePassword);

    private static string ErrorFor(IdentityResult result)
    {
        var codes = result.Errors.Select(e => e.Code).ToHashSet(StringComparer.Ordinal);
        if (codes.Contains(nameof(IdentityErrorDescriber.DuplicateEmail)) || codes.Contains(nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return AccountErrorCodes.EmailTaken;
        }

        if (codes.Contains(nameof(IdentityErrorDescriber.InvalidEmail)) || codes.Contains(nameof(IdentityErrorDescriber.InvalidUserName)))
        {
            return AccountErrorCodes.InvalidEmail;
        }

        if (codes.Contains(nameof(IdentityErrorDescriber.PasswordMismatch)))
        {
            return AccountErrorCodes.InvalidCredentials;
        }

        return AccountErrorCodes.WeakPassword;
    }

    private static string Describe(IdentityResult result) => string.Join(" ", result.Errors.Select(e => e.Code));
}
