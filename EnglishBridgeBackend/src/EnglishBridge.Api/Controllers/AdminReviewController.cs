using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>File de validation du contenu de l'IA : réservée aux administrateurs (spec serveur-mcp, M10).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/review")]
public sealed class AdminReviewController(IReviewService reviewService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery(Name = "status")] ContentStatus? status,
        [FromQuery(Name = "kind")] ReviewKind? kind,
        [FromQuery(Name = "theme_id")] Guid? themeId,
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "type")] ItemType? type,
        CancellationToken ct,
        [FromQuery(Name = "offset")] int offset = 0,
        [FromQuery(Name = "limit")] int limit = 50)
        => (await reviewService.ListAsync(new ReviewQuery(status, kind, themeId, level, type, offset, limit), ct)).ToActionResult();

    [HttpGet("count")]
    public async Task<IActionResult> Count(CancellationToken ct)
        => (await reviewService.CountAsync(ct)).ToActionResult();

    [HttpPost("validate")]
    public async Task<IActionResult> Validate(ReviewSelection selection, CancellationToken ct)
        => (await reviewService.ValidateAsync(selection, ct)).ToActionResult();

    /// <summary>Valide tout le contenu « à vérifier » qui répond aux filtres de l'écran (spec validation-globale).</summary>
    [HttpPost("validate-all")]
    public async Task<IActionResult> ValidateAll(
        [FromQuery(Name = "kind")] ReviewKind? kind,
        [FromQuery(Name = "theme_id")] Guid? themeId,
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "type")] ItemType? type,
        CancellationToken ct)
        => (await reviewService.ValidateAllAsync(new ReviewQuery(Kind: kind, ThemeId: themeId, Level: level, Type: type), ct)).ToActionResult();

    [HttpPost("reject")]
    public async Task<IActionResult> Reject(ReviewSelection selection, CancellationToken ct)
        => (await reviewService.RejectAsync(selection, ct)).ToActionResult();
}
