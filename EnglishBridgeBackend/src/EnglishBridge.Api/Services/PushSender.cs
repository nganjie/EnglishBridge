using System.Net;
using System.Text.Json;
using EnglishBridge.Api.Extensions;
using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using Microsoft.Extensions.Options;
using WebPush;
using WebPushSubscription = WebPush.PushSubscription;

namespace EnglishBridge.Api.Services;

/// <summary>
/// Envoie la notification signée avec les clés VAPID. Le contenu suit le format du service worker Angular :
/// un clic ouvre la page de la notification, ou la fait passer au premier plan.
/// </summary>
public sealed partial class PushSender(IOptions<PushOptions> options, ILogger<PushSender> logger) : IPushSender
{
    private static readonly WebPushClient Client = new();

    public async Task<PushDelivery> SendAsync(Entities.Data.PushSubscription subscription, PushMessage message, CancellationToken ct)
    {
        var push = options.Value;
        if (!push.IsConfigured)
        {
            return PushDelivery.Failed;
        }

        try
        {
            await Client.SendNotificationAsync(
                new WebPushSubscription(subscription.Endpoint, subscription.P256dh, subscription.Auth),
                Payload(message),
                new VapidDetails(push.Subject, push.PublicKey, push.PrivateKey),
                ct);
            return PushDelivery.Delivered;
        }
        catch (WebPushException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return PushDelivery.Gone;
        }
        catch (Exception exception) when (exception is WebPushException or HttpRequestException or ArgumentException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            LogFailed(logger, exception, subscription.Id);
            return PushDelivery.Failed;
        }
    }

    /// <summary>Contenu attendu par <c>@angular/service-worker</c> (clé <c>notification</c>, action au clic).</summary>
    public static string Payload(PushMessage message)
        => JsonSerializer.Serialize(new
        {
            notification = new
            {
                title = message.Title,
                body = message.Body,
                icon = "/icons/icon-192.png",
                badge = "/icons/badge-72.png",
                tag = message.Tag,
                data = new
                {
                    onActionClick = new
                    {
                        @default = new { operation = "navigateLastFocusedOrOpen", url = message.Url },
                    },
                },
            },
        });

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification non envoyée à l'abonnement {SubscriptionId}.")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid subscriptionId);
}
