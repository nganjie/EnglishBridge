import { Provider } from '@angular/core';
import { SwPush } from '@angular/service-worker';
import { BehaviorSubject } from 'rxjs';

/** SwPush simulé pour les tests : service worker actif ou non, abonnement de l'appareil modifiable. */
export class FakeSwPush {
  readonly subscription = new BehaviorSubject<PushSubscription | null>(null);
  readonly requested: string[] = [];

  constructor(readonly isEnabled = false) {}

  requestSubscription(options: { serverPublicKey: string }): Promise<PushSubscription> {
    this.requested.push(options.serverPublicKey);
    const endpoint = 'https://push.example.com/device';
    const subscription = {
      endpoint,
      toJSON: () => ({ endpoint, keys: { p256dh: 'p256dh-key', auth: 'auth-key' } }),
    } as unknown as PushSubscription;
    this.subscription.next(subscription);
    return Promise.resolve(subscription);
  }

  unsubscribe(): Promise<void> {
    this.subscription.next(null);
    return Promise.resolve();
  }
}

export function provideFakeSwPush(fake = new FakeSwPush()): Provider[] {
  return [{ provide: FakeSwPush, useValue: fake }, { provide: SwPush, useValue: fake }];
}
