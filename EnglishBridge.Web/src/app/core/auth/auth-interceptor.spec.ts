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
    expires_at: new Date(Date.now() + 3_600_000).toISOString(),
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
    expect(apiRequest.request.withCredentials).toBe(true);
    apiRequest.flush({});
    await api;

    const other = firstValueFrom(client.get('/assets/sound.json'));
    const request = http.expectOne('/assets/sound.json');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
    await other;
  });

  it('sur 401 : un seul renouvellement partagé, puis les requêtes sont rejouées', async () => {
    const a = firstValueFrom(client.get('/api/domains'));
    const b = firstValueFrom(client.get('/api/themes/t1/items'));
    http.expectOne('/api/domains').flush({}, UNAUTHORIZED);
    http.expectOne('/api/themes/t1/items').flush({}, UNAUTHORIZED);

    http.expectOne('/api/account/refresh').flush({ success: true, data: session('new') });
    const retriedA = http.expectOne('/api/domains');
    const retriedB = http.expectOne('/api/themes/t1/items');
    expect(retriedA.request.headers.get('Authorization')).toBe('Bearer new');
    retriedA.flush({ ok: 'a' });
    retriedB.flush({ ok: 'b' });

    expect(await a).toEqual({ ok: 'a' });
    expect(await b).toEqual({ ok: 'b' });
  });

  it('session perdue : renvoie vers la connexion avec la page d’origine', async () => {
    const call = firstValueFrom(client.get('/api/domains'));
    http.expectOne('/api/domains').flush({}, UNAUTHORIZED);
    http.expectOne('/api/account/refresh').flush({ success: false, error_code: 'account.invalid_refresh_token' }, UNAUTHORIZED);

    await expect(call).rejects.toBeTruthy();
    expect(navigate).toHaveBeenCalledWith(['/connexion'], { queryParams: { returnUrl: '/themes/t1' } });
  });

  it('ne renouvelle pas sur le 401 d’une connexion refusée', async () => {
    const call = firstValueFrom(client.post('/api/account/login', {}));
    http.expectOne('/api/account/login').flush({ success: false }, UNAUTHORIZED);

    await expect(call).rejects.toBeTruthy();
    http.expectNone('/api/account/refresh');
  });
});
