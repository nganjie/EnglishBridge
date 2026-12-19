using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Ai;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Immersion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>
/// Routes du serveur MCP : l'IA gère tout le contenu (spec serveur-mcp, M8). Les règles (statut « à vérifier »,
/// doublons, journal) sont celles des services, les mêmes que pour l'administration ; seule la validation
/// lui est fermée (M10).
/// </summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Ai)]
[Route("api/ai")]
public sealed class AiController(
    IAiContentService aiContentService,
    IDomainService domainService,
    IThemeService themeService,
    IItemService itemService,
    ILessonService lessonService,
    IExerciseService exerciseService,
    IContentImportService importService,
    IMistakeService mistakeService,
    IImmersionService immersionService) : ControllerBase
{
    public const int SearchLimit = 20;

    // Lecture

    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalog(CancellationToken ct)
        => (await aiContentService.GetCatalogAsync(ct)).ToActionResult();

    [HttpGet("themes/{id:guid}/content")]
    public async Task<IActionResult> GetThemeContent(Guid id, [FromQuery(Name = "level")] CefrLevel? level, CancellationToken ct)
        => (await aiContentService.GetThemeContentAsync(id, level, ct)).ToActionResult();

    /// <summary>Avancement par thème à un niveau (spec charte-editoriale, CE4).</summary>
    [HttpGet("coverage")]
    public async Task<IActionResult> GetCoverage([FromQuery(Name = "level")] CefrLevel? level, CancellationToken ct)
        => (await aiContentService.GetCoverageAsync(level ?? CefrLevel.A1, ct)).ToActionResult();

    /// <summary>Contenus rejetés avec leur motif (spec charte-editoriale, CE5).</summary>
    [HttpGet("rejections")]
    public async Task<IActionResult> GetRejections([FromQuery(Name = "limit")] int? limit, CancellationToken ct)
        => (await aiContentService.ListRejectionsAsync(limit, ct)).ToActionResult();

    [HttpGet("items/search")]
    public async Task<IActionResult> SearchItems([FromQuery(Name = "q")] string? q, [FromQuery(Name = "theme_id")] Guid? themeId, CancellationToken ct)
        => (await itemService.ListAsync(new ItemQuery(ThemeId: themeId, Q: q, Limit: SearchLimit), ct)).ToActionResult();

    /// <summary>Erreurs les plus faites par les apprenants, pour enrichir « Faux amis et pièges » (spec faux-amis, FA5).</summary>
    [HttpGet("mistakes")]
    public async Task<IActionResult> GetFrequentMistakes([FromQuery(Name = "limit")] int? limit, CancellationToken ct)
        => (await mistakeService.FrequentAsync(limit, ct)).ToActionResult();

    // Immersion (spec immersion, IM2 et IM7)

    [HttpGet("immersion/resources")]
    public async Task<IActionResult> ListResources(
        [FromQuery(Name = "theme_id")] Guid? themeId,
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "status")] ContentStatus? status,
        CancellationToken ct)
        => (await immersionService.ListAsync(new ResourceQuery(themeId, level, status), ct)).ToActionResult();

    [HttpPost("immersion/resources")]
    public async Task<IActionResult> CreateResource(SaveResourceRequest request, CancellationToken ct)
        => (await immersionService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("immersion/resources/{id:guid}")]
    public async Task<IActionResult> UpdateResource(Guid id, SaveResourceRequest request, CancellationToken ct)
        => (await immersionService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("immersion/resources/{id:guid}")]
    public async Task<IActionResult> DeleteResource(Guid id, CancellationToken ct)
        => (await immersionService.DeleteAsync(id, ct)).ToActionResult();

    /// <summary>Mots que les apprenants gardent le plus, avec <c>covered</c> quand un élément existe déjà.</summary>
    [HttpGet("immersion/saved-words")]
    public async Task<IActionResult> GetFrequentSavedWords([FromQuery(Name = "limit")] int? limit, CancellationToken ct)
        => (await immersionService.FrequentWordsAsync(limit, ct)).ToActionResult();

    // Domaines

    [HttpPost("domains")]
    public async Task<IActionResult> CreateDomain(CreateDomainRequest request, CancellationToken ct)
        => (await domainService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("domains/{id:guid}")]
    public async Task<IActionResult> UpdateDomain(Guid id, UpdateDomainRequest request, CancellationToken ct)
        => (await domainService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("domains/{id:guid}")]
    public async Task<IActionResult> DeleteDomain(Guid id, CancellationToken ct)
        => (await domainService.DeleteAsync(id, ct)).ToActionResult();

    [HttpPut("domains/order")]
    public async Task<IActionResult> ReorderDomains(ReorderRequest request, CancellationToken ct)
        => (await domainService.ReorderAsync(request, ct)).ToActionResult();

    // Thèmes

    [HttpPost("themes")]
    public async Task<IActionResult> CreateTheme(CreateThemeRequest request, CancellationToken ct)
        => (await themeService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("themes/{id:guid}")]
    public async Task<IActionResult> UpdateTheme(Guid id, UpdateThemeRequest request, CancellationToken ct)
        => (await themeService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("themes/{id:guid}")]
    public async Task<IActionResult> DeleteTheme(Guid id, CancellationToken ct)
        => (await themeService.DeleteAsync(id, ct)).ToActionResult();

    [HttpPut("domains/{id:guid}/themes/order")]
    public async Task<IActionResult> ReorderThemes(Guid id, ReorderRequest request, CancellationToken ct)
        => (await themeService.ReorderAsync(id, request, ct)).ToActionResult();

    // Éléments

    [HttpPost("themes/{id:guid}/items")]
    public async Task<IActionResult> AddItems(Guid id, AddItemsRequest request, CancellationToken ct)
        => (await aiContentService.AddItemsAsync(id, request, ct)).ToActionResult();

    [HttpPut("items/{id:guid}")]
    public async Task<IActionResult> UpdateItem(Guid id, SaveItemRequest request, CancellationToken ct)
        => (await itemService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("items/{id:guid}")]
    public async Task<IActionResult> DeleteItem(Guid id, CancellationToken ct)
        => (await itemService.DeleteAsync(id, ct)).ToActionResult();

    // Mini-cours

    [HttpPost("lessons")]
    public async Task<IActionResult> CreateLesson(SaveLessonRequest request, CancellationToken ct)
        => (await lessonService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("lessons/{id:guid}")]
    public async Task<IActionResult> UpdateLesson(Guid id, SaveLessonRequest request, CancellationToken ct)
        => (await lessonService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("lessons/{id:guid}")]
    public async Task<IActionResult> DeleteLesson(Guid id, CancellationToken ct)
        => (await lessonService.DeleteAsync(id, ct)).ToActionResult();

    // Exercices

    [HttpGet("exercises")]
    public async Task<IActionResult> ListExercises(
        [FromQuery(Name = "theme_id")] Guid? themeId,
        [FromQuery(Name = "level")] CefrLevel? level,
        [FromQuery(Name = "type")] ExerciseType? type,
        CancellationToken ct)
        => (await exerciseService.ListAsync(new ExerciseQuery(themeId, level, type), ct)).ToActionResult();

    [HttpPost("exercises")]
    public async Task<IActionResult> CreateExercise(SaveExerciseRequest request, CancellationToken ct)
        => (await exerciseService.CreateAsync(request, ct)).ToActionResult(StatusCodes.Status201Created);

    [HttpPut("exercises/{id:guid}")]
    public async Task<IActionResult> UpdateExercise(Guid id, SaveExerciseRequest request, CancellationToken ct)
        => (await exerciseService.UpdateAsync(id, request, ct)).ToActionResult();

    [HttpDelete("exercises/{id:guid}")]
    public async Task<IActionResult> DeleteExercise(Guid id, CancellationToken ct)
        => (await exerciseService.DeleteAsync(id, ct)).ToActionResult();

    // Import

    [HttpPost("import")]
    public async Task<IActionResult> Import(ImportDocument document, [FromQuery(Name = "dry_run")] bool dryRun, CancellationToken ct)
        => (await importService.ImportAsync(document, dryRun, ct)).ToActionResult();
}
