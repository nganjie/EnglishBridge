namespace EnglishBridge.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Pipeline HTTP : en-têtes du proxy frontal, erreurs, frontend compilé, CORS, authentification,
    /// limitation de débit, OpenAPI (en développement), contrôleurs, puis repli sur l'application.
    /// </summary>
    public static WebApplication UseEnglishBridge(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseFrontendFiles();
        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapControllers();
        app.MapFrontendFallback();
        return app;
    }
}
