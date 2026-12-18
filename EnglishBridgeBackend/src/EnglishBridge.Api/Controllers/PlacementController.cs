using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Tests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Test de positionnement de l'apprenant connecté ; chaque palier se passe par les routes de <c>api/tests</c>.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/placement")]
public sealed class PlacementController(IPlacementService placement) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
        => (await placement.GetAsync(ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Start(StartPlacementRequest? request, CancellationToken ct)
        => (await placement.StartAsync(request ?? new StartPlacementRequest(), ct)).ToActionResult();
}
