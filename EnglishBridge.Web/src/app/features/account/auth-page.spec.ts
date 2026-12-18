import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { SessionDto } from '../../core/auth/account-models';
import { AccountModule } from './account-module';
import { AuthPage, safeReturnUrl } from './auth-page';

const session = (mustChange = false): SessionDto => ({
  access_token: 't',
  expires_at: new Date(Date.now() + 2 * 24 * 3_600_000).toISOString(),
  profile: { id: 'u', email: 'a@b.c', display_name: 'Alex', starting_level: 'b1', roles: ['Learner'], must_change_password: mustChange },
});

async function render(mode: 'login' | 'register', returnUrl: string | null = null) {
  await TestBed.configureTestingModule({
    imports: [AccountModule],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { data: { mode }, queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) } },
      },
    ],
  }).compileComponents();

  const fixture: ComponentFixture<AuthPage> = TestBed.createComponent(AuthPage);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  return { fixture, el, http: TestBed.inject(HttpTestingController), navigate };
}

function type(el: HTMLElement, selector: string, value: string): void {
  const input = el.querySelector<HTMLInputElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

describe('AuthPage', () => {

  it('inscription : champs vérifiés avant tout envoi', async () => {
    const { fixture, el } = await render('register');
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    const errors = Array.from(el.querySelectorAll('.auth__error')).map((e) => e.textContent?.trim());
    expect(errors).toEqual(['Indique ton prénom (60 caractères au plus).', 'Adresse e-mail invalide.', '8 caractères minimum.']);
  });

  it('inscription : envoie le niveau choisi puis revient à la page demandée', async () => {
    const { fixture, el, http, navigate } = await render('register', '/themes/t1');
    type(el, '#displayName', ' Alex ');
    type(el, '#email', 'alex@example.com');
    type(el, '#password', 'long-enough');
    el.querySelectorAll<HTMLInputElement>('input[type=radio]')[2]!.click();
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    const request = http.expectOne('/api/account/register');
    expect(request.request.body).toEqual({ email: 'alex@example.com', display_name: 'Alex', password: 'long-enough', starting_level: 'b1' });
    request.flush({ success: true, data: session() });
    expect(navigate).toHaveBeenCalledWith('/themes/t1');
  });

  it('inscription sans page demandée : propose le test de positionnement', async () => {
    const { fixture, el, http, navigate } = await render('register');
    type(el, '#displayName', 'Alex');
    type(el, '#email', 'alex@example.com');
    type(el, '#password', 'long-enough');
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    http.expectOne('/api/account/register').flush({ success: true, data: session() });
    expect(navigate).toHaveBeenCalledWith('/tests/positionnement?bienvenue=1');
  });

  it('connexion refusée : message clair, sans redirection', async () => {
    const { fixture, el, http, navigate } = await render('login');
    type(el, '#email', 'alex@example.com');
    type(el, '#password', 'wrong');
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    const request = http.expectOne('/api/account/login');
    expect(request.request.body).toEqual({ email: 'alex@example.com', password: 'wrong' });
    request.flush({ success: false, error_code: 'account.invalid_credentials' }, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('E-mail ou mot de passe incorrect.');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('mot de passe temporaire : passe par le changement de mot de passe', async () => {
    const { fixture, el, http, navigate } = await render('login');
    type(el, '#email', 'alex@example.com');
    type(el, '#password', 'Temp1234abcd');
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();
    http.expectOne('/api/account/login').flush({ success: true, data: session(true) });

    expect(navigate).toHaveBeenCalledWith('/nouveau-mot-de-passe');
  });

  it('n’accepte qu’un retour vers une page de l’application', () => {
    expect(safeReturnUrl('/admin')).toBe('/admin');
    expect(safeReturnUrl('//evil.example')).toBe('/');
    expect(safeReturnUrl('https://evil.example')).toBe('/');
    expect(safeReturnUrl(null)).toBe('/');
  });
});
