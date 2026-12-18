import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiError } from './api-error';
import { StudyApi } from './study-api';

describe('StudyApi', () => {
  let api: StudyApi;
  let http: HttpTestingController;
  const tz = encodeURIComponent(Intl.DateTimeFormat().resolvedOptions().timeZone);

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(StudyApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('envoie le fuseau du navigateur avec chaque appel de session', async () => {
    const session = firstValueFrom(api.session());
    http.expectOne((r) => r.url === '/api/study/session' && r.params.get('tz') === decodeURIComponent(tz)).flush({ success: true, data: {} });
    await session;

    const seen = firstValueFrom(api.seen('i1'));
    const seenRequest = http.expectOne((r) => r.url === '/api/study/items/i1/seen' && r.params.has('tz'));
    expect(seenRequest.request.method).toBe('POST');
    seenRequest.flush({ success: true, data: {} });
    await seen;

    const answer = firstValueFrom(api.answer('c1', 'good', 2, 3100));
    const answerRequest = http.expectOne((r) => r.url === '/api/study/cards/c1/answer' && r.params.has('tz'));
    expect(answerRequest.request.body).toEqual({ rating: 'good', reps: 2, duration_ms: 3100 });
    answerRequest.flush({ success: true, data: {} });
    await answer;
  });

  it('corrige une réponse, choisit un thème et lit la progression', async () => {
    const check = firstValueFrom(api.check('c1', 'i am'));
    const checkRequest = http.expectOne('/api/study/cards/c1/check');
    expect(checkRequest.request.body).toEqual({ answer: 'i am' });
    checkRequest.flush({ success: true, data: { correct: true, expected: "I'm" } });
    expect(await check).toEqual({ correct: true, expected: "I'm" });

    const focus = firstValueFrom(api.setFocus('t1', 'b1'));
    const focusRequest = http.expectOne('/api/study/focus');
    expect(focusRequest.request.method).toBe('PUT');
    expect(focusRequest.request.body).toEqual({ theme_id: 't1', level: 'b1' });
    focusRequest.flush({ success: true, data: { theme_id: 't1', level: 'b1' } });
    await focus;

    const progress = firstValueFrom(api.themeProgress('t1'));
    http.expectOne('/api/themes/t1/progress').flush({ success: true, data: { items: [] } });
    await progress;
  });

  it('transforme un refus en ApiError', async () => {
    const answer = firstValueFrom(api.answer('c1', 'good', 0, null));
    http
      .expectOne((r) => r.url === '/api/study/cards/c1/answer')
      .flush({ success: false, error_code: 'study.card_not_due' }, { status: 409, statusText: 'Conflict' });

    const error = await answer.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).code).toBe('study.card_not_due');
  });
});
