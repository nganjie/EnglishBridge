import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AdminModule } from '../admin-module';
import { SettingsPage } from './settings-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const limits = { new_items_per_day: 10, max_reviews_per_day: 100, default_accent: 'en-GB' as const, daily_corrections: 10, daily_conversation_messages: 60 };

function settings() {
  return { ai_access_enabled: true, updated_at: null, limits, defaults: limits };
}

describe('SettingsPage', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SettingsPage);
    fixture.detectChanges();
    http.expectOne('/api/admin/settings').flush(ok(settings()));
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    return { fixture, http, el, toggle: el.querySelector<HTMLInputElement>('input[role=switch]')! };
  }

  it("coupe l'accès de l'IA d'un clic", async () => {
    const { fixture, http, el, toggle } = await render();
    expect(toggle.checked).toBe(true);
    expect(el.querySelector('[role=status]')?.textContent).toBe('Ouvert');

    toggle.click();
    const request = http.expectOne({ method: 'PUT', url: '/api/admin/settings/ai-access' });
    expect(request.request.body).toEqual({ enabled: false });
    request.flush(ok({ ...settings(), ai_access_enabled: false, updated_at: '2026-12-19T14:02:00Z' }));
    await fixture.whenStable();

    expect(el.querySelector('[role=status]')?.textContent).toContain('Coupé depuis le');
    http.verify();
  });

  it("remet l'interrupteur en place si l'API refuse", async () => {
    const { fixture, http, el, toggle } = await render();
    toggle.click();
    http.expectOne('/api/admin/settings/ai-access').flush(
      { success: false, error_code: 'auth.forbidden', error: null, message: null, data: null },
      { status: 403, statusText: 'Forbidden' },
    );
    await fixture.whenStable();

    expect(toggle.checked).toBe(true);
    expect(el.querySelector('[role=alert]')).not.toBeNull();
    http.verify();
  });

  it('enregistre les réglages et refuse une valeur hors limites', async () => {
    const { fixture, http, el } = await render();
    const input = el.querySelector<HTMLInputElement>('#new_items_per_day')!;
    input.value = '99';
    input.dispatchEvent(new Event('input'));
    input.dispatchEvent(new Event('blur'));
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();
    expect(el.querySelector('.field__error')?.textContent).toContain('Entre 1 et 50');
    http.expectNone('/api/admin/settings/limits');

    input.value = '15';
    input.dispatchEvent(new Event('input'));
    [...el.querySelectorAll<HTMLButtonElement>('.accent button')].find((b) => b.textContent === 'US')!.click();
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    const request = http.expectOne({ method: 'PUT', url: '/api/admin/settings/limits' });
    expect(request.request.body).toEqual({ ...limits, new_items_per_day: 15, default_accent: 'en-US' });
    request.flush(ok({ ...settings(), limits: { ...limits, new_items_per_day: 15, default_accent: 'en-US' } }));
    await fixture.whenStable();

    expect(el.textContent).toContain('Réglages enregistrés.');
    http.verify();
  });
});
