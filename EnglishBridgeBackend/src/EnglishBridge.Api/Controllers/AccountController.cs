using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EnglishBridge.Api.Controllers;

/// <summary>
/// Compte de l'utilisateur : inscription, connexion, renouvellement, profil (specs comptes et session-jwt).
/// La session est le seul jeton JWT, renvoyé dans la réponse ; aucun cookie.
/// </summary>
[ApiController]
[Route("api/account")]
public sealed class AccountController(IAccountService accounts, ICurrentUserService currentUser, IExportService exports, IPasswordResetService passwordReset) : ControllerBase
{
    /// <summary>Toutes les données de l'apprenant connecté, en JSON (spec export, EX4).</summary>
    [HttpGet("export")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> Export(CancellationToken ct)
        => (await exports.ExportLearnerAsync(ct)).ToActionResult();

    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
        => (await accounts.RegisterAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        => (await accounts.LoginAsync(request, ct)).ToActionResult();

    /// <summary>Mot de passe oublié : envoie un lien par e-mail ; même réponse que le compte existe ou non.</summary>
    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
        => (await passwordReset.RequestAsync(request, ct)).ToActionResult();

    /// <summary>Nouveau mot de passe avec le jeton reçu par e-mail ; l'utilisateur se connecte ensuite.</summary>
    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
        => (await passwordReset.ResetAsync(request, ct)).ToActionResult();

    /// <summary>Nouveau jeton de 2 jours, à partir du jeton encore valable (renouvellement automatique du frontend).</summary>
    [HttpPost("refresh")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> Refresh(CancellationToken ct)
        => (await accounts.RefreshAsync(UserId, ct)).ToActionResult();

    /// <summary>Déconnexion : les jetons déjà émis pour ce compte sont refusés.</summary>
    [HttpPost("logout")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await accounts.LogoutAsync(UserId, ct);
        return ApiResponse.Ok().ToActionResult();
    }

    [HttpGet("me")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> Me(CancellationToken ct)
        => (await accounts.GetProfileAsync(UserId, ct)).ToActionResult();

    [HttpPut("me")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request, CancellationToken ct)
        => (await accounts.UpdateProfileAsync(UserId, request, ct)).ToActionResult();

    [HttpPut("password")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
        => (await accounts.ChangePasswordAsync(UserId, request, ct)).ToActionResult();

    [HttpDelete("me")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken ct)
        => (await accounts.DeleteAsync(UserId, request, ct)).ToActionResult();

    private Guid UserId => currentUser.ActorId ?? throw new InvalidOperationException("Route réservée à un compte connecté.");
}
