using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Tests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Passages de l'apprenant connecté (test de fin de thème et mini-quiz).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/tests")]
public sealed class TestsController(ITestService testService) : ControllerBase
{
    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] int offset = 0, [FromQuery] int limit = 20, CancellationToken ct = default)
        => (await testService.GetHistoryAsync(offset, limit, ct)).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => (await testService.GetAsync(id, ct)).ToActionResult();

    [HttpPut("{id:guid}/answers/{index:int}")]
    public async Task<IActionResult> Answer(Guid id, int index, AnswerQuestionRequest request, CancellationToken ct)
        => (await testService.AnswerAsync(id, index, request, ct)).ToActionResult();

    [HttpPost("{id:guid}/finish")]
    public async Task<IActionResult> Finish(Guid id, CancellationToken ct)
        => (await testService.FinishAsync(id, ct)).ToActionResult();
}
