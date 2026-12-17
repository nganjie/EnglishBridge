using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Comptes vus depuis l'administration (spec comptes, C10).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/users")]
public sealed class AdminUsersController(IUserAdminService userAdmin, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        CancellationToken ct,
        [FromQuery(Name = "q")] string? q = null,
        [FromQuery(Name = "offset")] int offset = 0,
        [FromQuery(Name = "limit")] int limit = 25)
        => (await userAdmin.ListAsync(new UserQuery(q, offset, limit), ct)).ToActionResult();

    [HttpPut("{id:guid}/admin")]
    public async Task<IActionResult> SetAdmin(Guid id, SetAdminRequest request, CancellationToken ct)
        => (await userAdmin.SetAdminAsync(ActorId, id, request.IsAdmin, ct)).ToActionResult();

    [HttpPut("{id:guid}/disabled")]
    public async Task<IActionResult> SetDisabled(Guid id, SetDisabledRequest request, CancellationToken ct)
        => (await userAdmin.SetDisabledAsync(ActorId, id, request.IsDisabled, ct)).ToActionResult();

    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken ct)
        => (await userAdmin.ResetPasswordAsync(ActorId, id, ct)).ToActionResult();

    private Guid ActorId => currentUser.ActorId ?? throw new InvalidOperationException("Route réservée à un compte connecté.");
}
