using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Writing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Dictée et rédaction de l'apprenant connecté (spec dictee-ecriture).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/writing")]
public sealed class WritingController(IWritingService writing) : ControllerBase
{
    [HttpGet("dictation")]
    public async Task<IActionResult> Dictation(CancellationToken ct)
        => (await writing.DictationAsync(ct)).ToActionResult();

    [HttpPost("dictation/check")]
    public async Task<IActionResult> CheckDictation(CheckDictationRequest request, CancellationToken ct)
        => (await writing.CheckDictationAsync(request, ct)).ToActionResult();

    [HttpGet("options")]
    public async Task<IActionResult> Options(CancellationToken ct)
        => (await writing.OptionsAsync(ct)).ToActionResult();

    [HttpGet]
    public async Task<IActionResult> History(CancellationToken ct)
        => (await writing.HistoryAsync(ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Submit(SubmitWritingRequest request, CancellationToken ct)
        => (await writing.SubmitAsync(request, ct)).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => (await writing.GetAsync(id, ct)).ToActionResult();
}
