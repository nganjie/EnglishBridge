using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Tableau de bord de l'apprenant connecté. <c>tz</c> : fuseau IANA du navigateur.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/progress")]
public sealed class ProgressController(IDashboardService dashboard) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard([FromQuery] string? tz, CancellationToken ct)
        => (await dashboard.GetDashboardAsync(tz, ct)).ToActionResult();

    /// <summary>Série et mots acquis, pour le bandeau de l'accueil.</summary>
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] string? tz, CancellationToken ct)
        => (await dashboard.GetSummaryAsync(tz, ct)).ToActionResult();

    [HttpGet("domains")]
    public async Task<IActionResult> GetDomains(CancellationToken ct)
        => (await dashboard.GetDomainsAsync(ct)).ToActionResult();

    [HttpGet("weak-items")]
    public async Task<IActionResult> GetWeakItems([FromQuery] string? tz, CancellationToken ct)
        => (await dashboard.GetWeakItemsAsync(tz, ct)).ToActionResult();
}
