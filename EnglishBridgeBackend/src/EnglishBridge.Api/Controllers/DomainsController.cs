using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

/// <summary>Organisation du contenu vue par l'apprenant.</summary>
[ApiController]
[Authorize(Policy = AuthPolicies.Learner)]
[Route("api/domains")]
public sealed class DomainsController(IDomainService domainService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetCatalog(CancellationToken ct)
        => (await domainService.GetCatalogAsync(ct)).ToActionResult();
}
