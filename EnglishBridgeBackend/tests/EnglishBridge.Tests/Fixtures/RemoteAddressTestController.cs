using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>Endpoint présent uniquement dans les tests : renvoie l'adresse et le schéma vus par l'API.</summary>
[ApiController]
[Route("api/test/remote")]
public sealed class RemoteAddressTestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        Address = HttpContext.Connection.RemoteIpAddress?.ToString(),
        Scheme = HttpContext.Request.Scheme,
    });
}
