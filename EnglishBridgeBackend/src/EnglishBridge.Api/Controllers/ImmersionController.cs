using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Immersion de l'apprenant : ressources validées et mots gardés (spec immersion).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/immersion")]
public sealed class ImmersionController(IImmersionService immersion) : ControllerBase
{
    [HttpGet("resources")]
    public async Task<IActionResult> ListResources(
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "theme_id")] Guid? themeId,
        CancellationToken ct)
        => (await immersion.ListVisibleAsync(level, themeId, ct)).ToActionResult();

    [HttpGet("resources/{id:guid}")]
    public async Task<IActionResult> GetResource(Guid id, CancellationToken ct)
        => (await immersion.GetVisibleAsync(id, ct)).ToActionResult();

    [HttpGet("words")]
    public async Task<IActionResult> ListWords(CancellationToken ct)
        => (await immersion.ListWordsAsync(ct)).ToActionResult();

    [HttpPost("words")]
    public async Task<IActionResult> SaveWord(SaveWordRequest request, CancellationToken ct)
        => (await immersion.SaveWordAsync(request, ct)).ToActionResult();

    [HttpDelete("words/{id:guid}")]
    public async Task<IActionResult> DeleteWord(Guid id, CancellationToken ct)
        => (await immersion.DeleteWordAsync(id, ct)).ToActionResult();
}
