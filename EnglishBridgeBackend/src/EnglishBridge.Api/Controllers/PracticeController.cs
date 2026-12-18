using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Study;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>
/// Révision à la demande de l'apprenant connecté. La vérification d'une réponse tapée passe par
/// <c>POST /api/study/cards/{id}/check</c>.
/// </summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/practice")]
public sealed class PracticeController(IPracticeService practice) : ControllerBase
{
    [HttpGet("options")]
    public async Task<IActionResult> GetOptions(CancellationToken ct)
        => (await practice.GetOptionsAsync(ct)).ToActionResult();

    [HttpPost("sessions")]
    public async Task<IActionResult> Start(StartPracticeRequest request, CancellationToken ct)
        => (await practice.StartAsync(request, ct)).ToActionResult();

    [HttpPost("cards/{id:guid}/answer")]
    public async Task<IActionResult> Answer(Guid id, AnswerCardRequest request, CancellationToken ct)
        => (await practice.AnswerAsync(id, request, ct)).ToActionResult();
}
