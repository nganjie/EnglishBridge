using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Requête illisible (JSON mal formé, valeur d'énumération inconnue) : même enveloppe que les
/// autres erreurs, code « validation.invalid », détail par champ.
/// </summary>
public static class InvalidRequest
{
    public static IActionResult CreateResponse(ActionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var details = context.ModelState
            .Where(e => e.Value is { Errors.Count: > 0 })
            .ToDictionary(e => string.IsNullOrEmpty(e.Key) ? "body" : e.Key.TrimStart('$', '.'), _ => FieldErrorCodes.Invalid);

        return new BadRequestObjectResult(ApiResponse.Fail(ContentErrorCodes.ValidationInvalid, details: details));
    }
}
