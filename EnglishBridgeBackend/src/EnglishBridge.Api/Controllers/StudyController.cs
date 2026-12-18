using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Study;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Session de révision de l'apprenant connecté. <c>tz</c> : fuseau IANA du navigateur.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/study")]
public sealed class StudyController(IStudySessionService sessions, IProgressService progress, ITestService tests) : ControllerBase
{
    [HttpGet("session")]
    public async Task<IActionResult> GetSession([FromQuery] string? tz, CancellationToken ct)
        => (await sessions.GetAsync(tz, ct)).ToActionResult();

    [HttpPost("items/{id:guid}/seen")]
    public async Task<IActionResult> MarkSeen(Guid id, [FromQuery] string? tz, CancellationToken ct)
        => (await sessions.MarkSeenAsync(id, tz, ct)).ToActionResult();

    [HttpPost("lessons/{id:guid}/seen")]
    public async Task<IActionResult> MarkLessonSeen(Guid id, [FromQuery] string? tz, CancellationToken ct)
        => (await sessions.MarkLessonSeenAsync(id, tz, ct)).ToActionResult();

    /// <summary>Démarre (ou reprend) le mini-quiz du jour ; ses réponses passent par <c>api/tests</c>.</summary>
    [HttpPost("quiz")]
    public async Task<IActionResult> StartQuiz([FromQuery] string? tz, CancellationToken ct)
        => (await tests.StartQuizAsync(tz, ct)).ToActionResult();

    /// <summary>Passe le mini-quiz du jour et renvoie la session.</summary>
    [HttpPost("quiz/skip")]
    public async Task<IActionResult> SkipQuiz([FromQuery] string? tz, CancellationToken ct)
    {
        var skipped = await tests.SkipQuizAsync(tz, ct);
        return skipped.Success ? (await sessions.GetAsync(tz, ct)).ToActionResult() : skipped.ToActionResult();
    }

    [HttpPost("cards/{id:guid}/answer")]
    public async Task<IActionResult> Answer(Guid id, AnswerCardRequest request, [FromQuery] string? tz, CancellationToken ct)
        => (await sessions.AnswerAsync(id, request, tz, ct)).ToActionResult();

    [HttpPost("cards/{id:guid}/check")]
    public async Task<IActionResult> Check(Guid id, CheckAnswerRequest request, CancellationToken ct)
        => (await sessions.CheckAsync(id, request, ct)).ToActionResult();

    [HttpPut("focus")]
    public async Task<IActionResult> SetFocus(SetFocusRequest request, CancellationToken ct)
        => (await progress.SetFocusAsync(request, ct)).ToActionResult();

    [HttpDelete("focus")]
    public async Task<IActionResult> ClearFocus(CancellationToken ct)
        => (await progress.ClearFocusAsync(ct)).ToActionResult();
}
