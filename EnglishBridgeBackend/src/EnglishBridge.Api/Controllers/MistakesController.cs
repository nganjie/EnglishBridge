using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Pièges de l'apprenant connecté : ses erreurs relevées par l'IA (spec faux-amis).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/mistakes")]
public sealed class MistakesController(IMistakeService mistakes) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
        => (await mistakes.ListAsync(ct)).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Dismiss(Guid id, CancellationToken ct)
        => (await mistakes.DismissAsync(id, ct)).ToActionResult();
}
