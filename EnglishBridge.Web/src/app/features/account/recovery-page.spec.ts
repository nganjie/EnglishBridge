import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { AccountModule } from './account-module';
import { RecoveryPage } from './recovery-page';

const ok = { success: true, error_code: null, error: null, message: null, data: null };

async function render(mode: 'forgot' | 'reset', token: string | null = null) {
  await TestBed.configureTestingModule({
    imports: [AccountModule],
    providers: [
      provideZonelessChangeDetection(),
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: ActivatedRoute, useValue: { snapshot: { data: { mode }, queryParamMap: convertToParamMap(token ? { token } : {}) } } },
    ],
  }).compileComponents();
  const fixture: ComponentFixture<RecoveryPage> = TestBed.createComponent(RecoveryPage);
  fixture.detectChanges();
  await fixture.whenStable();
  return { fixture, element: fixture.nativeElement as HTMLElement, http: TestBed.inject(HttpTestingController) };
}

function type(element: HTMLElement, selector: string, value: string): void {
  const input = element.querySelector<HTMLInputElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

describe('RecoveryPage', () => {
  it("demande le lien et annonce l'envoi sans dire si le compte existe", async () => {
    const { fixture, element, http } = await render('forgot');
    type(element, '#email', ' alex@example.com ');
    element.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne('/api/account/forgot-password');
    expect(request.request.body).toEqual({ email: 'alex@example.com' });
    request.flush(ok);
    await fixture.whenStable();

    expect(element.querySelector('[role="status"]')!.textContent).toContain('Si un compte existe');
    http.verify();
  });

  it("signale que l'envoi d'e-mails n'est pas disponible", async () => {
    const { fixture, element, http } = await render('forgot');
    type(element, '#email', 'alex@example.com');
    element.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    http.expectOne('/api/account/forgot-password').flush(
      { success: false, error_code: 'account.email_unavailable', error: null, message: null, data: null },
      { status: 503, statusText: 'Service Unavailable' },
    );
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain("L'envoi d'e-mails n'est pas disponible");
  });

  it('enregistre le nouveau mot de passe avec le jeton du lien', async () => {
    const { fixture, element, http } = await render('reset', 'abc_123');
    type(element, '#next', 'a-fresh-secret');
    type(element, '#confirm', 'a-fresh-secret');
    element.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne('/api/account/reset-password');
    expect(request.request.body).toEqual({ token: 'abc_123', new_password: 'a-fresh-secret' });
    request.flush(ok);
    await fixture.whenStable();

    expect(element.textContent).toContain('Ton mot de passe est changé');
    expect(element.querySelector('a[href="/connexion"]')).not.toBeNull();
  });

  it('sans jeton, propose de demander un nouveau lien', async () => {
    const { element, http } = await render('reset');

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('Ce lien est incomplet');
    expect(element.querySelector('#next')).toBeNull();
    http.verify();
  });
});
