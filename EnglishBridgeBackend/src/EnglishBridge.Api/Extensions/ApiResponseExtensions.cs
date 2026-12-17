using EnglishBridge.Models;
using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Extensions;

public static class ApiResponseExtensions
{
    /// <summary>
    /// Traduit le résultat d'un service en réponse HTTP. Seul endroit où un code d'erreur
    /// devient un statut : 404 introuvable, 409 conflit, 400 validation, 422 règle métier.
    /// </summary>
    public static ObjectResult ToActionResult(this ApiResponse response, int successStatus = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(response);

        var status = response.Success ? successStatus : response.ErrorCode switch
        {
            ContentErrorCodes.NotFound => StatusCodes.Status404NotFound,
            AuthErrorCodes.InvalidToken => StatusCodes.Status401Unauthorized,
            AuthErrorCodes.Forbidden => StatusCodes.Status403Forbidden,
            ContentErrorCodes.Duplicate or ContentErrorCodes.NameTaken or ContentErrorCodes.ConcurrentUpdate => StatusCodes.Status409Conflict,
            ContentErrorCodes.ValidationInvalid or ContentErrorCodes.ImportInvalid => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

        return new ObjectResult(response) { StatusCode = status };
    }
}
