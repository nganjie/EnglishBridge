using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Réglages utiles à tous, même avant la connexion (accent de lecture par défaut).</summary>
[ApiController]
[AllowAnonymous]
[Route("api/settings")]
public sealed class SettingsController(IPlatformSettingsService settings) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => (await settings.GetPublicAsync(ct)).ToActionResult();
}
