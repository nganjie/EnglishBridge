using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
[Route("api/admin/items")]
public sealed class AdminItemsController(IItemService itemService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery(Name = "theme_id")] Guid? themeId,
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "type")] ItemType? type,
        [FromQuery(Name = "status")] ContentStatus? status,
        [FromQuery(Name = "q")] string? q,
        CancellationToken ct,
        [FromQuery(Name = "offset")] int offset = 0,
        [FromQuery(Name = "limit")] int limit = 50)
        => (await itemService.ListAsync(new ItemQuery(themeId, level, type, status, q, offset, limit), ct)).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => (await itemService.GetAsync(id, ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Create(SaveItemRequest request, CancellationToken ct)
        => (await itemService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveItemRequest request, CancellationToken ct)
        => (await itemService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => (await itemService.DeleteAsync(id, ct)).ToActionResult();
}
