using System.Security.Cryptography;
using System.Text;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Services;

public sealed partial class PasswordResetService(
    EnglishBridgeDataContext db,
    UserManager<User> users,
    IEmailService email,
    ISessionValidationService sessions,
    IOptions<AccountOptions> options,
    TimeProvider clock,
    ILogger<PasswordResetService> logger) : IPasswordResetService
{
    /// <summary>Durée de validité d'un lien (spec mot-de-passe-oublie, MO2).</summary>
    public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(1);

    /// <summary>Délai minimal entre deux e-mails pour un même compte (MO3).</summary>
    public static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(2);

    public const string ResetPath = "/reinitialiser-mot-de-passe";

    public async Task<ApiResponse> RequestAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!email.IsConfigured)
        {
            return ApiResponse.Fail(AccountErrorCodes.EmailUnavailable);
        }

        var address = request.Email?.Trim() ?? string.Empty;
        if (address.Length == 0)
        {
            return ApiResponse.Fail(AccountErrorCodes.InvalidEmail);
        }

        var user = await users.FindByEmailAsync(address);
        if (user is null || user.IsDisabled)
        {
            return ApiResponse.Ok();
        }

        var now = clock.GetUtcNow();
        var previous = await db.PasswordResetTokens.Where(t => t.UserId == user.Id && t.UsedAt == null).ToListAsync(ct);
        if (previous.Any(t => t.CreatedAt > now - ResendDelay))
        {
            return ApiResponse.Ok();
        }

        db.PasswordResetTokens.RemoveRange(previous);
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        db.PasswordResetTokens.Add(new PasswordResetToken { UserId = user.Id, TokenHash = Hash(token), CreatedAt = now, ExpiresAt = now + LinkLifetime });
        await db.SaveChangesAsync(ct);

        var link = $"{options.Value.AppUrl.TrimEnd('/')}{ResetPath}?token={token}";
        try
        {
            await email.SendAsync(user.Email!, "EnglishBridge : réinitialiser votre mot de passe", Body(user.DisplayName, link), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSendFailed(logger, ex);
            return ApiResponse.Fail(AccountErrorCodes.EmailUnavailable);
        }

        return ApiResponse.Ok();
    }

    public async Task<ApiResponse> ResetAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var now = clock.GetUtcNow();
        var hash = Hash(request.Token?.Trim() ?? string.Empty);
        var token = await db.PasswordResetTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        var user = token is null || token.UsedAt is not null || token.ExpiresAt <= now ? null : await users.FindByIdAsync(token.UserId.ToString());
        if (token is null || user is null || user.IsDisabled)
        {
            return ApiResponse.Fail(AccountErrorCodes.InvalidResetLink);
        }

        var password = request.NewPassword ?? string.Empty;
        var problems = new List<IdentityError>();
        foreach (var validator in users.PasswordValidators)
        {
            var result = await validator.ValidateAsync(users, user, password);
            problems.AddRange(result.Errors);
        }

        if (problems.Count > 0)
        {
            return ApiResponse.Fail(AccountErrorCodes.WeakPassword, string.Join(" ", problems.Select(e => e.Code)));
        }

        user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
        user.MustChangePassword = false;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        token.UsedAt = now;
        await db.SaveChangesAsync(ct);

        // Nouveau tampon de sécurité : les jetons d'accès déjà émis pour ce compte sont refusés.
        await users.UpdateSecurityStampAsync(user);
        sessions.Forget(user.Id);
        return ApiResponse.Ok();
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Body(string name, string link) => $"""
        Bonjour {name},

        Vous avez demandé à réinitialiser votre mot de passe EnglishBridge. Ouvrez ce lien pour en choisir un nouveau :

        {link}

        Ce lien est valable une heure et ne sert qu'une fois. Si vous n'êtes pas à l'origine de cette demande, ignorez cet e-mail : votre mot de passe ne change pas.

        EnglishBridge
        """;

    [LoggerMessage(Level = LogLevel.Error, Message = "Échec de l'envoi de l'e-mail de réinitialisation du mot de passe.")]
    private static partial void LogSendFailed(ILogger logger, Exception exception);
}
