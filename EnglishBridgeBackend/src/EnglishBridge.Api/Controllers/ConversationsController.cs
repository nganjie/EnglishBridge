using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Conversations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Conversations de l'apprenant connecté avec l'IA (spec conversations-ia).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/conversations")]
public sealed class ConversationsController(IConversationService conversations) : ControllerBase
{
    [HttpGet("options")]
    public async Task<IActionResult> Options(CancellationToken ct)
        => (await conversations.OptionsAsync(ct)).ToActionResult();

    [HttpGet]
    public async Task<IActionResult> History(CancellationToken ct)
        => (await conversations.HistoryAsync(ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Start(StartConversationRequest request, CancellationToken ct)
        => (await conversations.StartAsync(request, ct)).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => (await conversations.GetAsync(id, ct)).ToActionResult();

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> Send(Guid id, SendMessageRequest request, CancellationToken ct)
        => (await conversations.SendAsync(id, request, ct)).ToActionResult();

    [HttpPost("{id:guid}/end")]
    public async Task<IActionResult> End(Guid id, CancellationToken ct)
        => (await conversations.EndAsync(id, ct)).ToActionResult();
}
