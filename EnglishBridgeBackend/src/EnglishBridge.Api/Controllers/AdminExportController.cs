using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Export de tout le contenu validé, au format de l'import (spec export, EX1).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/export")]
public sealed class AdminExportController(IExportService exports) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Export(CancellationToken ct)
        => (await exports.ExportContentAsync(ct)).ToActionResult();
}
