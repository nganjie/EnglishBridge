import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SessionDto } from './account-models';
import { authInterceptor } from './auth-interceptor';
import { AuthService } from './auth-service';

function session(token: string): SessionDto {
  return {
    access_token: token,
    expires_at: new Date(Date.now() + 2 * 24 * 3_600_000).toISOString(),
    profile: { id: 'u1', email: 'a@b.c', display_name: 'Alex', starting_level: 'a1', roles: ['Learner'], must_change_password: false },
  };
}

const UNAUTHORIZED = { status: 401, statusText: 'Unauthorized' };

describe('authInterceptor', () => {
  let client: HttpClient;
  let http: HttpTestingController;
  let navigate: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    navigate = vi.fn().mockResolvedValue(true);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: Router, useValue: { navigate, navigateByUrl: vi.fn(), url: '/themes/t1' } },
      ],
    });
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    const auth = TestBed.inject(AuthService);
    const login = firstValueFrom(auth.login({ email: 'a@b.c', password: 'x', remember_me: true }));
    http.expectOne('/api/account/login').flush({ success: true, data: session('old') });
    await login;
  });

  afterEach(() => http.verify());

  it('ajoute le jeton d’accès aux appels de l’API, pas aux autres', async () => {
    const api = firstValueFrom(client.get('/api/domains'));
    const apiRequest = http.expectOne('/api/domains');
    expect(apiRequest.request.headers.get('Authorization')).toBe('Bearer old');
    apiRequest.flush({});
    await api;

    const other = firstValueFrom(client.get('/assets/sound.json'));
    const request = http.expectOne('/assets/sound.json');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
    await other;
  });

  it('sur 401 : session fermée, retour à la connexion avec la page d’origine', async () => {
    const call = firstValueFrom(client.get('/api/domains'));
    http.expectOne('/api/domains').flush({}, UNAUTHORIZED);

    await expect(call).rejects.toBeTruthy();
    http.expectNone('/api/account/refresh');
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/connexion'], { queryParams: { returnUrl: '/themes/t1' } });
  });

  it('envoie le jeton au renouvellement, pas à la connexion', async () => {
    const refreshed = firstValueFrom(TestBed.inject(AuthService).refresh());
    const refresh = http.expectOne('/api/account/refresh');
    expect(refresh.request.headers.get('Authorization')).toBe('Bearer old');
    refresh.flush({ success: true, data: session('new') });
    expect(await refreshed).toBe('new');

    const call = firstValueFrom(client.post('/api/account/login', {}));
    const login = http.expectOne('/api/account/login');
    expect(login.request.headers.has('Authorization')).toBe(false);
    login.flush({ success: false }, UNAUTHORIZED);

    await expect(call).rejects.toBeTruthy();
    expect(navigate).not.toHaveBeenCalled();
  });
});
