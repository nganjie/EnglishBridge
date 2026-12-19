using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Défis hebdomadaires de l'apprenant connecté. <c>tz</c> : fuseau IANA du navigateur.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/challenges")]
public sealed class ChallengesController(IChallengeService challenges) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? tz, CancellationToken ct)
        => (await challenges.GetAsync(tz, ct)).ToActionResult();
}
