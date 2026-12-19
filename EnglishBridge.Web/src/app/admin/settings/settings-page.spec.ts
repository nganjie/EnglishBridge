import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AdminModule } from '../admin-module';
import { SettingsPage } from './settings-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

describe('SettingsPage', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SettingsPage);
    fixture.detectChanges();
    http.expectOne('/api/admin/settings').flush(ok({ ai_access_enabled: true, updated_at: null }));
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
    request.flush(ok({ ai_access_enabled: false, updated_at: '2026-12-19T14:02:00Z' }));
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
});
