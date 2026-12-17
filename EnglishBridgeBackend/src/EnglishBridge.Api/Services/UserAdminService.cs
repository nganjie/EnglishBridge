using System.Security.Cryptography;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Api.Services;

public sealed class UserAdminService(
    EnglishBridgeDataContext db,
    UserManager<User> users,
    ITokenService tokens,
    ISessionValidationService sessions) : IUserAdminService
{
    private const int MaxPageSize = 100;
    private const string PasswordAlphabet = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<ApiResponse<PaginatedResponse<UserSummaryDto>>> ListAsync(UserQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);

        var source = db.Users.AsNoTracking();
        var q = query.Q?.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            var pattern = $"%{q.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
            source = source.Where(u => EF.Functions.ILike(u.Email!, pattern) || EF.Functions.ILike(u.DisplayName, pattern));
        }

        var offset = Math.Max(query.Offset, 0);
        var limit = Math.Clamp(query.Limit, 1, MaxPageSize);
        var total = await source.CountAsync(ct);
        var page = await source
            .OrderByDescending(u => u.CreatedAt)
            .ThenBy(u => u.Id)
            .Skip(offset)
            .Take(limit)
            .Select(u => new
            {
                User = u,
                IsAdmin = db.UserRoles.Any(r => r.UserId == u.Id && r.RoleId == Role.AdminId),
            })
            .ToListAsync(ct);

        var data = page.Select(p => ToSummary(p.User, p.IsAdmin)).ToList();
        return ApiResponse<PaginatedResponse<UserSummaryDto>>.Ok(new PaginatedResponse<UserSummaryDto>(new PageMeta(offset, limit, total), data));
    }

    public async Task<ApiResponse<UserSummaryDto>> SetAdminAsync(Guid actorId, Guid userId, bool isAdmin, CancellationToken ct)
    {
        if (actorId == userId)
        {
            return ApiResponse<UserSummaryDto>.Fail(AccountErrorCodes.NotYourself);
        }

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ApiResponse<UserSummaryDto>.Fail(AccountErrorCodes.NotFound);
        }

        var wasAdmin = await users.IsInRoleAsync(user, Role.Admin);
        if (wasAdmin && !isAdmin)
        {
            if (!user.IsDisabled && await ActiveAdminCountAsync() <= 1)
            {
                return ApiResponse<UserSummaryDto>.Fail(AccountErrorCodes.LastAdmin);
            }

            await users.RemoveFromRoleAsync(user, Role.Admin);
        }
        else if (!wasAdmin && isAdmin)
        {
            await users.AddToRoleAsync(user, Role.Admin);
        }

        if (wasAdmin != isAdmin)
        {
            // Les rôles sont dans le jeton d'accès : le tampon change pour qu'il soit renouvelé avec les nouveaux rôles.
            await users.UpdateSecurityStampAsync(user);
            sessions.Forget(user.Id);
        }

        return ApiResponse<UserSummaryDto>.Ok(ToSummary(user, isAdmin));
    }

    public async Task<ApiResponse<UserSummaryDto>> SetDisabledAsync(Guid actorId, Guid userId, bool isDisabled, CancellationToken ct)
    {
        if (actorId == userId)
        {
            return ApiResponse<UserSummaryDto>.Fail(AccountErrorCodes.NotYourself);
        }

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ApiResponse<UserSummaryDto>.Fail(AccountErrorCodes.NotFound);
        }

        var isAdmin = await users.IsInRoleAsync(user, Role.Admin);
        if (isDisabled && !user.IsDisabled && isAdmin && await ActiveAdminCountAsync() <= 1)
        {
            return ApiResponse<UserSummaryDto>.Fail(AccountErrorCodes.LastAdmin);
        }

        if (user.IsDisabled != isDisabled)
        {
            user.IsDisabled = isDisabled;
            await users.UpdateAsync(user);
            if (isDisabled)
            {
                // Le tampon change : les jetons d'accès déjà émis sont refusés dès la prochaine vérification.
                await users.UpdateSecurityStampAsync(user);
                await tokens.RevokeAllAsync(user.Id, ct);
                sessions.Forget(user.Id);
            }
        }

        return ApiResponse<UserSummaryDto>.Ok(ToSummary(user, isAdmin));
    }

    public async Task<ApiResponse<TemporaryPasswordDto>> ResetPasswordAsync(Guid actorId, Guid userId, CancellationToken ct)
    {
        if (actorId == userId)
        {
            return ApiResponse<TemporaryPasswordDto>.Fail(AccountErrorCodes.NotYourself);
        }

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ApiResponse<TemporaryPasswordDto>.Fail(AccountErrorCodes.NotFound);
        }

        var password = RandomNumberGenerator.GetString(PasswordAlphabet, 14);
        await users.RemovePasswordAsync(user);
        var added = await users.AddPasswordAsync(user, password);
        if (!added.Succeeded)
        {
            throw new InvalidOperationException("Mot de passe temporaire refusé : " + string.Join(" ", added.Errors.Select(e => e.Code)));
        }

        user.MustChangePassword = true;
        await users.UpdateAsync(user);
        await users.ResetAccessFailedCountAsync(user);
        await users.SetLockoutEndDateAsync(user, null);
        await tokens.RevokeAllAsync(user.Id, ct);
        sessions.Forget(user.Id);
        return ApiResponse<TemporaryPasswordDto>.Ok(new TemporaryPasswordDto(password));
    }

    private async Task<int> ActiveAdminCountAsync() => (await users.GetUsersInRoleAsync(Role.Admin)).Count(u => !u.IsDisabled);

    private static UserSummaryDto ToSummary(User user, bool isAdmin) =>
        new(user.Id, user.Email ?? string.Empty, user.DisplayName, isAdmin, user.IsDisabled, user.CreatedAt, user.LastLoginAt);
}
