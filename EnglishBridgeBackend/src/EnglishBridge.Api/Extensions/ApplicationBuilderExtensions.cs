namespace EnglishBridge.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Pipeline HTTP : en-têtes du proxy frontal, erreurs, CORS, authentification, limitation de débit,
    /// OpenAPI (en développement), contrôleurs, puis 404 JSON pour une route <c>/api</c> inconnue.
    /// </summary>
    public static WebApplication UseEnglishBridge(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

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
}
