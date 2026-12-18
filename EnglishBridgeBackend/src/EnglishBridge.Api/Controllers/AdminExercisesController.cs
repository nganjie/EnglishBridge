using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/exercises")]
public sealed class AdminExercisesController(IExerciseService exerciseService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery(Name = "theme_id")] Guid? themeId,
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "type")] ExerciseType? type,
        [FromQuery(Name = "status")] ContentStatus? status,
        CancellationToken ct)
        => (await exerciseService.ListAsync(new ExerciseQuery(themeId, level, type, status), ct)).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => (await exerciseService.GetAsync(id, ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Create(SaveExerciseRequest request, CancellationToken ct)
        => (await exerciseService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveExerciseRequest request, CancellationToken ct)
        => (await exerciseService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => (await exerciseService.DeleteAsync(id, ct)).ToActionResult();
}
