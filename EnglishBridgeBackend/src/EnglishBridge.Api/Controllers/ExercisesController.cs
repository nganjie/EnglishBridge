using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Study;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Exercices de vérification des mini-cours, vus par l'apprenant.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api")]
public sealed class ExercisesController(ITestService testService) : ControllerBase
{
    [HttpGet("lessons/{id:guid}/exercises")]
    public async Task<IActionResult> GetLessonExercises(Guid id, CancellationToken ct)
        => (await testService.GetLessonExercisesAsync(id, ct)).ToActionResult();

    [HttpPost("exercises/{id:guid}/check")]
    public async Task<IActionResult> Check(Guid id, CheckExerciseRequest request, CancellationToken ct)
        => (await testService.CheckExerciseAsync(id, request, ct)).ToActionResult();
}
