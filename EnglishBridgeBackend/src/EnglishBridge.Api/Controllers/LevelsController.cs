using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Niveaux de l'apprenant connecté : page « Tests » et tests de niveau.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
public sealed class LevelsController(ILevelService levels) : ControllerBase
{
    [HttpGet("api/tests/overview")]
    public async Task<IActionResult> Overview(CancellationToken ct)
        => (await levels.GetOverviewAsync(ct)).ToActionResult();

    [HttpPost("api/levels/{level}/test")]
    public async Task<IActionResult> StartTest(CefrLevel level, CancellationToken ct)
        => (await levels.StartLevelTestAsync(level, ct)).ToActionResult();
}
