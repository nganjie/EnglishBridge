using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Tests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Contenu validé d'un thème, vu par l'apprenant.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/themes")]
public sealed class ThemesController(
    IItemService itemService,
    ILessonService lessonService,
    IProgressService progressService,
    ITestService testService) : ControllerBase
{
    [HttpGet("{id:guid}/items")]
    public async Task<IActionResult> GetItems(Guid id, [FromQuery(Name = "level")] CefrLevel? level, CancellationToken ct)
        => (await itemService.GetValidatedForThemeAsync(id, level, ct)).ToActionResult();

    [HttpGet("{id:guid}/lessons")]
    public async Task<IActionResult> GetLessons(Guid id, [FromQuery(Name = "level")] CefrLevel? level, CancellationToken ct)
        => (await lessonService.GetValidatedForThemeAsync(id, level, ct)).ToActionResult();

    /// <summary>État de chaque élément validé du thème pour l'apprenant connecté.</summary>
    [HttpGet("{id:guid}/progress")]
    public async Task<IActionResult> GetProgress(Guid id, CancellationToken ct)
        => (await progressService.GetThemeAsync(id, ct)).ToActionResult();

    /// <summary>Test de fin de thème à un niveau : ouvert ou non, meilleure note, thème validé, passages.</summary>
    [HttpGet("{id:guid}/test")]
    public async Task<IActionResult> GetTest(Guid id, [FromQuery(Name = "level")] CefrLevel? level, CancellationToken ct)
        => (await testService.GetThemeStatusAsync(id, level, ct)).ToActionResult();

    /// <summary>Démarre le test, ou reprend le passage en cours.</summary>
    [HttpPost("{id:guid}/test")]
    public async Task<IActionResult> StartTest(Guid id, StartThemeTestRequest request, CancellationToken ct)
        => (await testService.StartThemeTestAsync(id, request, ct)).ToActionResult();
}
