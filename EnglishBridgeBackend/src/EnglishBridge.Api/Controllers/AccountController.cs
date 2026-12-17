using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EnglishBridge.Api.Controllers;

/// <summary>
/// Compte de l'utilisateur : inscription, connexion, renouvellement, profil (spec comptes).
/// Le jeton d'accès est renvoyé dans la réponse ; le jeton de renouvellement voyage dans un cookie
/// <c>HttpOnly</c>, <c>SameSite=Strict</c>, limité à <c>/api/account</c>.
/// </summary>
[ApiController]
[Route("api/account")]
public sealed class AccountController(IAccountService accounts, ITokenService tokens, ICurrentUserService currentUser) : ControllerBase
{
    public const string RefreshCookie = "eb_refresh";

    public const string CookiePath = "/api/account";

    private const string RequestedWithHeader = "X-Requested-With";

    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
        => Session(await accounts.RegisterAsync(request, ct), StatusCodes.Status201Created);

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        => Session(await accounts.LoginAsync(request, ct));

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        if (!HasRequestedWith())
        {
            return ApiResponse.Fail(AuthErrorCodes.MissingRequestedWith).ToActionResult();
        }

        var result = await accounts.RefreshAsync(Request.Cookies[RefreshCookie], ct);
        if (!result.Success)
        {
            ClearCookie();
        }

        return Session(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (!HasRequestedWith())
        {
            return ApiResponse.Fail(AuthErrorCodes.MissingRequestedWith).ToActionResult();
        }

        await accounts.LogoutAsync(Request.Cookies[RefreshCookie], ct);
        ClearCookie();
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
    {
        var persistent = await tokens.IsPersistentAsync(Request.Cookies[RefreshCookie], ct);
        return Session(await accounts.ChangePasswordAsync(UserId, request, persistent, ct));
    }

    [HttpDelete("me")]
    [Authorize(Policy = AuthPolicies.Learner)]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken ct)
    {
        var result = await accounts.DeleteAsync(UserId, request, ct);
        if (result.Success)
        {
            ClearCookie();
        }

        return result.ToActionResult();
    }

    private Guid UserId => currentUser.ActorId ?? throw new InvalidOperationException("Route réservée à un compte connecté.");

    private bool HasRequestedWith() => !string.IsNullOrEmpty(Request.Headers[RequestedWithHeader]);

    private ObjectResult Session(ApiResponse<SessionResult> result, int successStatus = StatusCodes.Status200OK)
    {
        if (!result.Success)
        {
            return ApiResponse<SessionDto>.Fail(result.ErrorCode!, result.Error).ToActionResult();
        }

        var refresh = result.Data!.RefreshToken;
        Response.Cookies.Append(RefreshCookie, refresh.Token, CookieOptions(refresh.Persistent ? refresh.ExpiresAt : null));
        return ApiResponse<SessionDto>.Ok(result.Data.Session).ToActionResult(successStatus);
    }

    private void ClearCookie() => Response.Cookies.Delete(RefreshCookie, CookieOptions(null));

    private static CookieOptions CookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = CookiePath,
        Expires = expires,
        IsEssential = true,
    };
}
