using EnglishBridge.Models;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Service du frontend Angular compilé (<c>wwwroot</c>) : fichiers statiques, repli sur
/// <c>index.html</c> pour les routes de l'application, 404 JSON pour les routes <c>/api</c> inconnues.
/// </summary>
public static class FrontendHosting
{
    public const string IndexFile = "index.html";

    private const string LongCache = "public, max-age=31536000, immutable";
    private const string ShortCache = "public, max-age=86400";

    /// <summary>Fichiers statiques et en-têtes de cache (à placer avant le routage).</summary>
    public static WebApplication UseFrontendFiles(this WebApplication app)
    {
        app.UseStaticFiles(StaticOptions());
        return app;
    }

    /// <summary>Routes de repli, à déclarer après les contrôleurs.</summary>
    public static WebApplication MapFrontendFallback(this WebApplication app)
    {
        app.MapFallback("/api/{**rest}", async context =>
        {
            var json = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(ApiResponse.Fail("server.not_found"), json, context.RequestAborted);
        });
        app.MapFallbackToFile(IndexFile, StaticOptions());
        return app;
    }

    /// <summary>
    /// Politique de cache : <c>index.html</c> toujours revalidé (une mise à jour est vue aussitôt) ;
    /// scripts, styles et <c>media/</c>, dont le nom porte une empreinte, gardés un an ; le reste un jour.
    /// </summary>
    public static string CacheControlFor(string requestPath, string fileName)
    {
        ArgumentNullException.ThrowIfNull(requestPath);
        ArgumentNullException.ThrowIfNull(fileName);
        var name = fileName;
        if (name.Equals(IndexFile, StringComparison.OrdinalIgnoreCase))
        {
            return "no-cache";
        }

        var hashed = requestPath.TrimStart('/').StartsWith("media/", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".css", StringComparison.OrdinalIgnoreCase);
        return hashed ? LongCache : ShortCache;
    }

    private static StaticFileOptions StaticOptions() => new()
    {
        OnPrepareResponse = context =>
            context.Context.Response.Headers[HeaderNames.CacheControl] = CacheControlFor(context.Context.Request.Path.Value ?? string.Empty, context.File.Name),
    };
}
