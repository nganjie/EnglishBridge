using EnglishBridge.Models;

namespace EnglishBridge.Api.Extensions;

/// <summary>Réponses 401 et 403 au format <see cref="ApiResponse"/>, communes aux schémas d'authentification.</summary>
internal static class AuthResponses
{
    public static Task WriteAsync(HttpResponse response, int status, string errorCode)
    {
        response.StatusCode = status;
        if (status == StatusCodes.Status401Unauthorized)
        {
            response.Headers.WWWAuthenticate = "Bearer";
        }

        return response.WriteAsJsonAsync(ApiResponse.Fail(errorCode), response.HttpContext.RequestAborted);
    }
}
