using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/domains")]
public sealed class AdminDomainsController(IDomainService domainService, IThemeService themeService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetTree(CancellationToken ct)
        => (await domainService.GetTreeAsync(ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Create(CreateDomainRequest request, CancellationToken ct)
        => (await domainService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateDomainRequest request, CancellationToken ct)
        => (await domainService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => (await domainService.DeleteAsync(id, ct)).ToActionResult();

    [HttpPut("order")]
    public async Task<IActionResult> Reorder(ReorderRequest request, CancellationToken ct)
        => (await domainService.ReorderAsync(request, ct)).ToActionResult();

    [HttpPut("{id:guid}/themes/order")]
    public async Task<IActionResult> ReorderThemes(Guid id, ReorderRequest request, CancellationToken ct)
        => (await themeService.ReorderAsync(id, request, ct)).ToActionResult();
}
