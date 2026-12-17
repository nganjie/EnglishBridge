namespace EnglishBridge.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    /// <summary>Pipeline HTTP : erreurs, CORS, OpenAPI (en développement) et contrôleurs.</summary>
    public static WebApplication UseEnglishBridge(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseExceptionHandler();
        app.UseCors();
        app.UseMiddleware<AiTokenMiddleware>();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapControllers();
        return app;
    }
}
