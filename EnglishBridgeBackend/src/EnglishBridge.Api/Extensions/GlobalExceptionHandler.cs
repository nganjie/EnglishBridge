using EnglishBridge.Models;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Transforme toute exception non gérée en ApiResponse 500. Le message de l'exception
/// n'est renvoyé qu'en développement, pour ne rien divulguer ailleurs.
/// </summary>
public sealed partial class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment,
    IOptions<JsonOptions> jsonOptions) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        LogUnhandledException(logger, exception, httpContext.Request.Method, httpContext.Request.Path);

        var response = ApiResponse.Fail(
            "server.unexpected",
            error: environment.IsDevelopment() ? exception.Message : null);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(response, jsonOptions.Value.SerializerOptions, cancellationToken);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception on {Method} {Path}")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception, string method, string path);
}
