import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SessionDto } from './account-models';
import { authInterceptor } from './auth-interceptor';
import { AuthService, RENEW_BEFORE_MS, SESSION_KEY } from './auth-service';

const DAY = 24 * 3600 * 1000;

function session(token: string, expiresInMs = 2 * DAY, roles: ('Learner' | 'Admin')[] = ['Learner']): SessionDto {
  return {
    access_token: token,
    expires_at: new Date(Date.now() + expiresInMs).toISOString(),
    profile: { id: 'u1', email: 'a@b.c', display_name: 'Alex', starting_level: 'a1', roles, must_change_password: false },
  };
}

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;
  let navigateByUrl: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    navigateByUrl = vi.fn().mockResolvedValue(true);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: Router, useValue: { navigateByUrl, navigate: vi.fn(), url: '/' } },
      ],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
    localStorage.clear();
    sessionStorage.clear();
  });

  async function login(rememberMe: boolean, data = session('t1')): Promise<void> {
    const done = firstValueFrom(auth.login({ email: 'a@b.c', password: 'x', remember_me: rememberMe }));
    const request = http.expectOne('/api/account/login');
    expect(request.request.body).toEqual({ email: 'a@b.c', password: 'x' });
    request.flush({ success: true, data });
    await done;
  }

  it('« Rester connecté » garde le jeton dans localStorage, sinon dans sessionStorage', async () => {
    await login(true);
    expect(JSON.parse(localStorage.getItem(SESSION_KEY)!).access_token).toBe('t1');
    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull();

    await login(false, session('t2'));
    expect(sessionStorage.getItem(SESSION_KEY)).not.toBeNull();
    expect(localStorage.getItem(SESSION_KEY)).toBeNull();
  });

  it('rétablit au démarrage une session gardée encore valable, sans appel', async () => {
    localStorage.setItem(SESSION_KEY, JSON.stringify(session('t1', 2 * DAY, ['Learner', 'Admin'])));

    await auth.restore();

    http.expectNone('/api/account/refresh');
    expect(auth.accessToken()).toBe('t1');
    expect(auth.isAdmin()).toBe(true);
  });

  it('renouvelle au démarrage un jeton qui expire dans moins d’un jour', async () => {
    sessionStorage.setItem(SESSION_KEY, JSON.stringify(session('t1', DAY / 2)));

    const restored = auth.restore();
    const request = http.expectOne('/api/account/refresh');
    expect(request.request.headers.get('Authorization')).toBe('Bearer t1');
    request.flush({ success: true, data: session('t2') });
    await restored;

    expect(auth.accessToken()).toBe('t2');
    expect(JSON.parse(sessionStorage.getItem(SESSION_KEY)!).access_token).toBe('t2');
  });

  it('efface un jeton expiré ou illisible et démarre sans session', async () => {
    localStorage.setItem(SESSION_KEY, JSON.stringify(session('old', -1000)));
    sessionStorage.setItem(SESSION_KEY, '{not json');

    await auth.restore();

    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_KEY)).toBeNull();
    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull();
  });

  it('renouvelle le jeton un jour avant son expiration', async () => {
    vi.useFakeTimers();
    await login(true, session('t1', RENEW_BEFORE_MS + 60_000));

    vi.advanceTimersByTime(59_000);
    http.expectNone('/api/account/refresh');
    vi.advanceTimersByTime(2_000);
    http.expectOne('/api/account/refresh').flush({ success: true, data: session('t2') });

    expect(auth.accessToken()).toBe('t2');
  });

  it('ferme la session si le renouvellement est refusé, la garde sur une erreur réseau', async () => {
    await login(true);

    const offline = firstValueFrom(auth.refresh());
    http.expectOne('/api/account/refresh').error(new ProgressEvent('error'));
    expect(await offline).toBe('t1');
    expect(auth.isAuthenticated()).toBe(true);

    const refused = firstValueFrom(auth.refresh());
    http.expectOne('/api/account/refresh').flush({ success: false, error_code: 'auth.unauthenticated' }, { status: 401, statusText: 'Unauthorized' });
    expect(await refused).toBeNull();
    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_KEY)).toBeNull();
  });

  it('partage un seul renouvellement entre appels simultanés', async () => {
    await login(true);
    const first = firstValueFrom(auth.refresh());
    const second = firstValueFrom(auth.refresh());
    http.expectOne('/api/account/refresh').flush({ success: true, data: session('t9') });

    expect(await first).toBe('t9');
    expect(await second).toBe('t9');
  });

  it('se déconnecte : jeton effacé, retour à la connexion', async () => {
    await login(true);

    const logout = auth.logout();
    const request = http.expectOne('/api/account/logout');
    expect(request.request.headers.get('Authorization')).toBe('Bearer t1');
    request.flush({ success: true });
    await logout;

    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_KEY)).toBeNull();
    expect(navigateByUrl).toHaveBeenCalledWith('/connexion');
  });

  it('met à jour le profil en gardant la session', async () => {
    await login(true);

    const updated = firstValueFrom(auth.updateProfile({ display_name: 'Sam', starting_level: 'b2' }));
    const request = http.expectOne('/api/account/me');
    expect(request.request.headers.get('Authorization')).toBe('Bearer t1');
    request.flush({ success: true, data: { ...session('t1').profile, display_name: 'Sam', starting_level: 'b2' } });
    await updated;

    expect(auth.profile()?.display_name).toBe('Sam');
    expect(JSON.parse(localStorage.getItem(SESSION_KEY)!).profile.display_name).toBe('Sam');
  });
});
