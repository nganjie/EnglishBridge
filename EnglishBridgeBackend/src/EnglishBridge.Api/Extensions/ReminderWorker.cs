using EnglishBridge.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Tâche de fond des rappels (spec rappels, N9) : chaque minute, envoie les rappels et bilans dus.
/// Sans clés VAPID, elle s'arrête aussitôt : les rappels sont désactivés.
/// </summary>
public sealed partial class ReminderWorker(
    IServiceScopeFactory scopes,
    IOptions<PushOptions> options,
    TimeProvider clock,
    ILogger<ReminderWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsConfigured)
        {
            LogDisabled(logger);
            return;
        }

        using var timer = new PeriodicTimer(Period, clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IReminderService>().SendDueAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogFailed(logger, exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Clés Push absentes : les rappels par notification sont désactivés.")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Échec de l'envoi des rappels.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
