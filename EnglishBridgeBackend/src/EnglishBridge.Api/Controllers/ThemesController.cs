using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Contenu validé d'un thème, vu par l'apprenant.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/themes")]
public sealed class ThemesController(IItemService itemService, ILessonService lessonService) : ControllerBase
{
    [HttpGet("{id:guid}/items")]
    public async Task<IActionResult> GetItems(Guid id, [FromQuery(Name = "level")] CefrLevel? level, CancellationToken ct)
        => (await itemService.GetValidatedForThemeAsync(id, level, ct)).ToActionResult();

    [HttpGet("{id:guid}/lessons")]
    public async Task<IActionResult> GetLessons(Guid id, [FromQuery(Name = "level")] CefrLevel? level, CancellationToken ct)
        => (await lessonService.GetValidatedForThemeAsync(id, level, ct)).ToActionResult();
}
