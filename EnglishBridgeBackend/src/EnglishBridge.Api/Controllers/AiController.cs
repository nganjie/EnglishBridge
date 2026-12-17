using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>
/// Routes du serveur MCP : l'IA gère tout le contenu (spec serveur-mcp, M8). Les règles (statut « à vérifier »,
/// doublons, journal) sont celles des services, les mêmes que pour l'administration.
/// </summary>
[ApiController]
[AiOnly]
[Route("api/ai")]
public sealed class AiController(IItemService itemService, ILessonService lessonService) : ControllerBase
{
    [HttpPut("items/{id:guid}")]
    public async Task<IActionResult> UpdateItem(Guid id, SaveItemRequest request, CancellationToken ct)
        => (await itemService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("items/{id:guid}")]
    public async Task<IActionResult> DeleteItem(Guid id, CancellationToken ct)
        => (await itemService.DeleteAsync(id, ct)).ToActionResult();

    [HttpPost("lessons")]
    public async Task<IActionResult> CreateLesson(SaveLessonRequest request, CancellationToken ct)
        => (await lessonService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("lessons/{id:guid}")]
    public async Task<IActionResult> UpdateLesson(Guid id, SaveLessonRequest request, CancellationToken ct)
        => (await lessonService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("lessons/{id:guid}")]
    public async Task<IActionResult> DeleteLesson(Guid id, CancellationToken ct)
        => (await lessonService.DeleteAsync(id, ct)).ToActionResult();
}
