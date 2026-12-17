using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController(IHealthService healthService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<HealthDto>>> Get(CancellationToken ct)
    {
        var result = await healthService.CheckAsync(ct);

        return result.Success ? Ok(result) : StatusCode(StatusCodes.Status503ServiceUnavailable, result);
    }
}
