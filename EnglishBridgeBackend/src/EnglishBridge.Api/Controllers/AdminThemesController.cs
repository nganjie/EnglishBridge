using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/themes")]
public sealed class AdminThemesController(IThemeService themeService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateThemeRequest request, CancellationToken ct)
        => (await themeService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateThemeRequest request, CancellationToken ct)
        => (await themeService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => (await themeService.DeleteAsync(id, ct)).ToActionResult();
}
