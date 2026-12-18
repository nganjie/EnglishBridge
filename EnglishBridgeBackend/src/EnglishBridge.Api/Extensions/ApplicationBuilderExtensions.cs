namespace EnglishBridge.Api.Extensions;

public static partial class ApplicationBuilderExtensions
{
    /// <summary>
    /// Pipeline HTTP : en-têtes du proxy frontal, erreurs, CORS, authentification, limitation de débit,
    /// OpenAPI (en développement), contrôleurs, puis 404 JSON pour une route <c>/api</c> inconnue.
    /// </summary>
    public static WebApplication UseEnglishBridge(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        LogCorsOrigins(app);

        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapControllers();
        app.MapApiFallback();
        return app;
    }

    /// <summary>Journalise les origines autorisées (diagnostic des erreurs CORS) ; aucune hors développement : avertissement.</summary>
    private static void LogCorsOrigins(WebApplication app)
    {
        var origins = CorsOrigins.Read(app.Configuration);
        if (origins.Length > 0)
        {
            LogAllowedOrigins(app.Logger, origins);
        }
        else if (!app.Environment.IsDevelopment())
        {
            LogNoAllowedOrigin(app.Logger);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Origines autorisées (CORS) : {Origins}")]
    private static partial void LogAllowedOrigins(ILogger logger, IEnumerable<string> origins);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Aucune origine autorisée (CORS) : le site ne pourra pas appeler l'API.")]
    private static partial void LogNoAllowedOrigin(ILogger logger);
}
