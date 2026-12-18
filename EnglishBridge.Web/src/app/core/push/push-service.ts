import { Injectable, inject } from '@angular/core';
import { SwPush } from '@angular/service-worker';
import { firstValueFrom, take } from 'rxjs';
import { ReminderApi } from '../api/reminder-api';
import { ReminderSettingsDto } from '../api/reminder-models';

export type PushPermission = NotificationPermission | 'unsupported';

/**
 * Abonnement de cet appareil aux notifications (spec rappels, N1, N5). Le clic sur une notification
 * est géré par le service worker Angular (action « navigateLastFocusedOrOpen » envoyée par l'API).
 */
@Injectable({ providedIn: 'root' })
export class PushService {
  private readonly swPush = inject(SwPush);
  private readonly api = inject(ReminderApi);

  /** Faux en développement et sur les navigateurs sans service worker ni notifications (iPhone hors écran d'accueil). */
  get supported(): boolean {
    return this.swPush.isEnabled && typeof Notification !== 'undefined';
  }

  permission(): PushPermission {
    return this.supported ? Notification.permission : 'unsupported';
  }

  /** Adresse de l'abonnement de cet appareil, s'il en a un. */
  async currentEndpoint(): Promise<string | null> {
    if (!this.supported) {
      return null;
    }

    const subscription = await firstValueFrom(this.swPush.subscription.pipe(take(1)));
    return subscription?.endpoint ?? null;
  }

  /** Demande l'autorisation si besoin, abonne l'appareil et l'enregistre auprès de l'API. */
  async subscribe(publicKey: string): Promise<ReminderSettingsDto> {
    const subscription = await this.swPush.requestSubscription({ serverPublicKey: publicKey });
    const json = subscription.toJSON();
    return firstValueFrom(
      this.api.subscribe({
        endpoint: subscription.endpoint,
        keys: { p256dh: json.keys?.['p256dh'] ?? '', auth: json.keys?.['auth'] ?? '' },
        user_agent: navigator.userAgent,
      }),
    );
  }

  /** Désabonne cet appareil ; renvoie les réglages à jour, ou rien s'il n'était pas abonné. */
  async unsubscribe(): Promise<ReminderSettingsDto | null> {
    const endpoint = await this.currentEndpoint();
    if (!endpoint) {
      return null;
    }

    const settings = await firstValueFrom(this.api.unsubscribe(endpoint));
    await this.swPush.unsubscribe();
    return settings;
  }
}
