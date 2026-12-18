using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Study;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Rappels par notification de l'apprenant connecté (spec rappels).</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/reminders")]
public sealed class RemindersController(IReminderService reminders) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
        => (await reminders.GetAsync(ct)).ToActionResult();

    [HttpPut]
    public async Task<IActionResult> Update(UpdateReminderSettingsRequest request, CancellationToken ct)
        => (await reminders.UpdateAsync(request, ct)).ToActionResult();

    [HttpPost("subscriptions")]
    public async Task<IActionResult> Subscribe(SubscribeRequest request, CancellationToken ct)
        => (await reminders.SubscribeAsync(request, ct)).ToActionResult();

    [HttpDelete("subscriptions")]
    public async Task<IActionResult> Unsubscribe([FromQuery] string? endpoint, CancellationToken ct)
        => (await reminders.UnsubscribeAsync(endpoint, ct)).ToActionResult();

    [HttpPost("test")]
    public async Task<IActionResult> SendTest(CancellationToken ct)
        => (await reminders.SendTestAsync(ct)).ToActionResult();
}
