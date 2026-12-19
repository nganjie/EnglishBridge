using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>
/// Ressources d'immersion côté administration (spec sources-immersion-admin) : celles de l'administrateur sont validées d'office,
/// celles de l'IA passent par la file « À vérifier » (spec immersion, IM2).
/// </summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/immersion/resources")]
public sealed class AdminImmersionController(IImmersionService immersion) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery(Name = "theme_id")] Guid? themeId,
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "status")] ContentStatus? status,
        CancellationToken ct)
        => (await immersion.ListAsync(new ResourceQuery(themeId, level, status), ct)).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => (await immersion.GetAsync(id, ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Create(SaveResourceRequest request, CancellationToken ct)
        => (await immersion.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveResourceRequest request, CancellationToken ct)
        => (await immersion.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => (await immersion.DeleteAsync(id, ct)).ToActionResult();
}
