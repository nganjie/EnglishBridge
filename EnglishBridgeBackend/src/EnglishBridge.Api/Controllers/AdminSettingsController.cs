using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/settings")]
public sealed class AdminSettingsController(IPlatformSettingsService settings) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => (await settings.GetAsync(ct)).ToActionResult();

    [HttpPut("ai-access")]
    public async Task<IActionResult> SetAiAccess(SetAiAccessRequest request, CancellationToken ct)
        => (await settings.SetAiAccessAsync(request, ct)).ToActionResult();

    [HttpPut("limits")]
    public async Task<IActionResult> SaveLimits(SaveLimitsRequest request, CancellationToken ct)
        => (await settings.SaveLimitsAsync(request, ct)).ToActionResult();
}
