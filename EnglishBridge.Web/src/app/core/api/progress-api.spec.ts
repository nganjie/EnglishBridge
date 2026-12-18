import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiError } from './api-error';
import { ProgressApi } from './progress-api';
import { formatStudyTime } from './progress-models';

describe('ProgressApi', () => {
  let api: ProgressApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ProgressApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('envoie le fuseau avec les lectures qui comptent des jours', async () => {
    const dashboard = firstValueFrom(api.dashboard());
    http.expectOne((r) => r.url === '/api/progress/dashboard' && r.params.has('tz')).flush({ success: true, data: { current_streak: 2 } });
    expect((await dashboard).current_streak).toBe(2);

    const summary = firstValueFrom(api.summary());
    http.expectOne((r) => r.url === '/api/progress/summary' && r.params.has('tz')).flush({ success: true, data: {} });
    await summary;

    const weak = firstValueFrom(api.weakItems());
    http.expectOne((r) => r.url === '/api/progress/weak-items' && r.params.has('tz')).flush({ success: true, data: [] });
    await weak;
  });

  it('lit les domaines et pagine l’historique des tests', async () => {
    const domains = firstValueFrom(api.domains());
    http.expectOne('/api/progress/domains').flush({ success: true, data: [] });
    await domains;

    const history = firstValueFrom(api.testHistory(20, 20));
    http
      .expectOne((r) => r.url === '/api/tests/history' && r.params.get('offset') === '20' && r.params.get('limit') === '20')
      .flush({ success: true, data: { meta: { offset: 20, limit: 20, total: 21 }, data: [] } });
    expect((await history).meta.total).toBe(21);
  });

  it('transforme un refus en ApiError', async () => {
    const dashboard = firstValueFrom(api.dashboard());
    http
      .expectOne((r) => r.url === '/api/progress/dashboard')
      .flush({ success: false, error_code: 'auth.forbidden' }, { status: 403, statusText: 'Forbidden' });
    await expect(dashboard).rejects.toBeInstanceOf(ApiError);
  });

  it('formate le temps d’étude', () => {
    expect(formatStudyTime(59)).toBe('0 min');
    expect(formatStudyTime(35 * 60)).toBe('35 min');
    expect(formatStudyTime(2 * 3600)).toBe('2 h');
    expect(formatStudyTime(6 * 3600 + 5 * 60)).toBe('6 h 05');
  });
});
