import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ReminderSettingsDto } from '../../core/api/reminder-models';
import { FakeSwPush, provideFakeSwPush } from '../../core/push/push-testing';
import { ProfileModule } from './profile-module';
import { ReminderSettings } from './reminder-settings';

const SETTINGS: ReminderSettingsDto = {
  available: true,
  public_key: 'server-key',
  enabled: false,
  time: '19:00',
  days: [1, 2, 3, 4, 5, 6, 7],
  time_zone: 'Europe/Paris',
  weekly_report: false,
  devices: [],
};

const DEVICE = { id: 'd', endpoint: 'https://push.example.com/device', user_agent: 'Firefox', created_at: '2026-12-18T10:00:00Z' };

describe('ReminderSettings', () => {
  afterEach(() => vi.unstubAllGlobals());

  async function render(settings: ReminderSettingsDto = SETTINGS, swEnabled = true, permission: NotificationPermission = 'default') {
    vi.stubGlobal('Notification', { permission });
    const sw = new FakeSwPush(swEnabled);
    await TestBed.configureTestingModule({
      imports: [ProfileModule],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideFakeSwPush(sw)],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ReminderSettings);
    await fixture.whenStable();
    http.expectOne('/api/reminders').flush({ success: true, data: settings });
    await fixture.whenStable();
    return { fixture, el: fixture.nativeElement as HTMLElement, http, sw };
  }

  async function settle(fixture: { whenStable(): Promise<unknown> }): Promise<void> {
    for (let i = 0; i < 4; i++) {
      await fixture.whenStable();
      await new Promise((resolve) => setTimeout(resolve));
    }
  }

  it('active le rappel quotidien et abonne cet appareil', async () => {
    const { fixture, el, http, sw } = await render();

    const daily = el.querySelectorAll<HTMLInputElement>('input[role=switch]')[0];
    daily.checked = true;
    daily.dispatchEvent(new Event('change'));
    await settle(fixture);

    const update = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/reminders');
    expect(update.request.body).toEqual(expect.objectContaining({ enabled: true, time: '19:00', days: [1, 2, 3, 4, 5, 6, 7], weekly_report: false }));
    update.flush({ success: true, data: { ...SETTINGS, enabled: true } });
    await settle(fixture);

    expect(sw.requested).toEqual(['server-key']);
    const subscribe = http.expectOne('/api/reminders/subscriptions');
    expect(subscribe.request.body).toEqual(expect.objectContaining({ endpoint: DEVICE.endpoint, keys: { p256dh: 'p256dh-key', auth: 'auth-key' } }));
    subscribe.flush({ success: true, data: { ...SETTINGS, enabled: true, devices: [DEVICE] } });
    await settle(fixture);

    expect(el.textContent).toContain('Reçoit les rappels.');
    expect(el.querySelector('.device__test')?.textContent).toContain('Envoyer un essai');
    http.verify();
  });

  it('change l’heure et les jours, et revient en arrière si le serveur refuse', async () => {
    const { fixture, el, http } = await render();

    const time = el.querySelector<HTMLSelectElement>('#reminder-time')!;
    time.value = '07:45';
    time.dispatchEvent(new Event('change'));
    await settle(fixture);
    http.expectOne((r) => r.method === 'PUT').flush({ success: true, data: { ...SETTINGS, time: '07:45' } });
    await settle(fixture);

    el.querySelector<HTMLButtonElement>('button[aria-label=dimanche]')!.click();
    await settle(fixture);
    const days = http.expectOne((r) => r.method === 'PUT');
    expect(days.request.body.days).toEqual([1, 2, 3, 4, 5, 6]);
    expect(days.request.body.time).toBe('07:45');
    days.flush({ success: false, error_code: 'reminder.invalid_request' });
    await settle(fixture);

    expect(el.querySelector('button[aria-label=dimanche]')?.getAttribute('aria-pressed')).toBe('true');
    expect(el.querySelector('[data-kind=danger]')?.textContent).toContain('Réglage invalide.');
    http.verify();
  });

  it('envoie un essai et le désabonnement de cet appareil', async () => {
    const { fixture, el, http, sw } = await render({ ...SETTINGS, enabled: true, devices: [DEVICE] });
    await sw.requestSubscription({ serverPublicKey: 'server-key' });
    TestBed.inject(FakeSwPush).requested.length = 0;
    fixture.componentRef.instance.ngOnInit();
    http.expectOne('/api/reminders').flush({ success: true, data: { ...SETTINGS, enabled: true, devices: [DEVICE] } });
    await settle(fixture);
    expect(el.textContent).toContain('Reçoit les rappels.');

    el.querySelector<HTMLButtonElement>('.device__test')!.click();
    await settle(fixture);
    http.expectOne('/api/reminders/test').flush({ success: true, data: { delivered: 1, devices: 1 } });
    await settle(fixture);
    expect(el.querySelector('[data-kind=success]')?.textContent).toContain('Notification envoyée à 1 appareil.');

    el.querySelector<HTMLButtonElement>('.device__action')!.click();
    await settle(fixture);
    const remove = http.expectOne((r) => r.method === 'DELETE');
    expect(remove.request.params.get('endpoint')).toBe(DEVICE.endpoint);
    remove.flush({ success: true, data: { ...SETTINGS, enabled: true } });
    await settle(fixture);
    expect(el.textContent).toContain('Ne reçoit pas encore les rappels.');
    http.verify();
  });

  it('explique pourquoi les rappels sont indisponibles', async () => {
    const server = await render({ ...SETTINGS, available: false, public_key: null });
    expect(server.el.textContent).toContain('Les rappels ne sont pas encore activés sur ce serveur.');
    expect(server.el.querySelector<HTMLInputElement>('input[role=switch]')!.disabled).toBe(true);
    expect(server.el.querySelector('.device')).toBeNull();
    TestBed.resetTestingModule();

    const browser = await render(SETTINGS, false);
    expect(browser.el.textContent).toContain('ajoute d’abord EnglishBridge à l’écran d’accueil');
    TestBed.resetTestingModule();

    const denied = await render(SETTINGS, true, 'denied');
    expect(denied.el.textContent).toContain('Les notifications sont bloquées pour ce site');
  });
});
