namespace EnglishBridge.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    /// <summary>Pipeline HTTP : erreurs, CORS, authentification, limitation de débit, OpenAPI (en développement) et contrôleurs.</summary>
    public static WebApplication UseEnglishBridge(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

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
        return app;
    }
}
