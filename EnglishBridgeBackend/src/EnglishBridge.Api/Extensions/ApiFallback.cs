using EnglishBridge.Models;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Route de repli de l'API : une route <c>/api</c> inconnue répond 404 en <see cref="ApiResponse"/>
/// plutôt qu'avec un corps vide. Le site est servi par son propre conteneur, pas par l'API.
/// </summary>
public static class ApiFallback
{
    public const string NotFoundCode = "server.not_found";

    /// <summary>À déclarer après les contrôleurs.</summary>
    public static WebApplication MapApiFallback(this WebApplication app)
    {
        app.MapFallback("/api/{**rest}", async context =>
        {
            var json = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(ApiResponse.Fail(NotFoundCode), json, context.RequestAborted);
        });
        return app;
    }
}
