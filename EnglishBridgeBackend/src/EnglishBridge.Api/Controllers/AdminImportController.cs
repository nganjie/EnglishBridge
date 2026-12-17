using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/import")]
public sealed class AdminImportController(IContentImportService importService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Import(ImportDocument document, [FromQuery(Name = "dry_run")] bool dryRun, CancellationToken ct)
        => (await importService.ImportAsync(document, dryRun, ct)).ToActionResult();
}
