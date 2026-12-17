using ModelContextProtocol;

namespace EnglishBridge.Mcp.Services;

/// <summary>
/// Refus de l'API, ou API injoignable. Dérive de <see cref="McpException"/> : le SDK renvoie alors son message
/// à l'IA comme résultat d'outil en erreur, pour qu'elle puisse corriger (code, champs, élément existant).
/// </summary>
public sealed class ApiCallException : McpException
{
    public const string UnavailableCode = "api.unavailable";

    public ApiCallException()
    {
    }

    public ApiCallException(string message)
        : base(message)
    {
    }

    public ApiCallException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public ApiCallException(string errorCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }

    public string? ErrorCode { get; }
}
