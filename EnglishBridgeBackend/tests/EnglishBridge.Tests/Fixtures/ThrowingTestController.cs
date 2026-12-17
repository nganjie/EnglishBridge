using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>Endpoint présent uniquement dans les tests, pour vérifier la gestion globale des erreurs.</summary>
[ApiController]
[Route("api/test/throw")]
public sealed class ThrowingTestController : ControllerBase
{
    [HttpGet]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822", Justification = "Une action MVC doit être une méthode d'instance.")]
    public IActionResult Get() => throw new InvalidOperationException("Erreur volontaire de test.");
}
