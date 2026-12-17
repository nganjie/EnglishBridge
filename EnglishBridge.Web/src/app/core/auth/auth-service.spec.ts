import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SessionDto } from './account-models';
import { authInterceptor } from './auth-interceptor';
import { AuthService, REFRESH_MARGIN_MS } from './auth-service';

function session(token: string, expiresInMs = 2 * 24 * 3600 * 1000, roles: ('Learner' | 'Admin')[] = ['Learner']): SessionDto {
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
  });

  it('rétablit la session au démarrage par le cookie de renouvellement', async () => {
    const restored = auth.restore();
    const request = http.expectOne('/api/account/refresh');
    expect(request.request.headers.get('X-Requested-With')).toBe('XMLHttpRequest');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({ success: true, data: session('t1', undefined, ['Learner', 'Admin']) });
    await restored;

    expect(auth.accessToken()).toBe('t1');
    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.isAdmin()).toBe(true);
  });

  it('démarre sans session quand le cookie est absent ou refusé', async () => {
    const restored = auth.restore();
    http.expectOne('/api/account/refresh').flush({ success: false, error_code: 'account.invalid_refresh_token' }, { status: 401, statusText: 'Unauthorized' });
    await restored;

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.accessToken()).toBeNull();
  });

  it('renouvelle le jeton peu avant son expiration', async () => {
    vi.useFakeTimers();
    const login = firstValueFrom(auth.login({ email: 'a@b.c', password: 'x', remember_me: true }));
    http.expectOne('/api/account/login').flush({ success: true, data: session('t1', REFRESH_MARGIN_MS + 60_000) });
    await login;

    vi.advanceTimersByTime(59_000);
    http.expectNone('/api/account/refresh');
    vi.advanceTimersByTime(2_000);
    http.expectOne('/api/account/refresh').flush({ success: true, data: session('t2') });

    expect(auth.accessToken()).toBe('t2');
  });

  it('partage un seul renouvellement entre appels simultanés', async () => {
    const first = firstValueFrom(auth.refresh());
    const second = firstValueFrom(auth.refresh());
    http.expectOne('/api/account/refresh').flush({ success: true, data: session('t9') });

    expect(await first).toBe('t9');
    expect(await second).toBe('t9');
  });

  it('se déconnecte : cookie révoqué, session fermée, retour à la connexion', async () => {
    const login = firstValueFrom(auth.login({ email: 'a@b.c', password: 'x', remember_me: false }));
    http.expectOne('/api/account/login').flush({ success: true, data: session('t1') });
    await login;

    const logout = auth.logout();
    const request = http.expectOne('/api/account/logout');
    expect(request.request.headers.get('X-Requested-With')).toBe('XMLHttpRequest');
    request.flush({ success: true });
    await logout;

    expect(auth.isAuthenticated()).toBe(false);
    expect(navigateByUrl).toHaveBeenCalledWith('/connexion');
  });

  it('met à jour le profil en gardant la session', async () => {
    const login = firstValueFrom(auth.login({ email: 'a@b.c', password: 'x', remember_me: true }));
    http.expectOne('/api/account/login').flush({ success: true, data: session('t1') });
    await login;

    const updated = firstValueFrom(auth.updateProfile({ display_name: 'Sam', starting_level: 'b2' }));
    const request = http.expectOne('/api/account/me');
    expect(request.request.headers.get('Authorization')).toBe('Bearer t1');
    request.flush({ success: true, data: { ...session('t1').profile, display_name: 'Sam', starting_level: 'b2' } });
    await updated;

    expect(auth.profile()?.display_name).toBe('Sam');
    expect(auth.accessToken()).toBe('t1');
  });
});
