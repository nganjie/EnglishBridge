import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiError } from './api-error';
import { LearnerApi } from './learner-api';

describe('LearnerApi', () => {
  let api: LearnerApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(LearnerApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lit le catalogue et le contenu d’un thème, filtré par niveau si demandé', async () => {
    const catalog = firstValueFrom(api.catalog());
    http.expectOne('/api/domains').flush({ success: true, data: [] });
    expect(await catalog).toEqual([]);

    const items = firstValueFrom(api.themeItems('t1', 'b1'));
    http.expectOne('/api/themes/t1/items?level=b1').flush({ success: true, data: [] });
    await items;

    const lessons = firstValueFrom(api.themeLessons('t1'));
    http.expectOne('/api/themes/t1/lessons').flush({ success: true, data: [] });
    await lessons;
  });

  it('transforme un refus en ApiError', async () => {
    const items = firstValueFrom(api.themeItems('missing'));
    http.expectOne('/api/themes/missing/items').flush({ success: false, error_code: 'content.not_found' }, { status: 404, statusText: 'Not Found' });

    const error = await items.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).code).toBe('content.not_found');
  });
});
