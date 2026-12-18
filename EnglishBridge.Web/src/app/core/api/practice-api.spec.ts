import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiError } from './api-error';
import { PracticeApi } from './practice-api';

describe('PracticeApi', () => {
  let api: PracticeApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(PracticeApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lit les choix, démarre une séance et note une carte', async () => {
    const options = firstValueFrom(api.options());
    http.expectOne('/api/practice/options').flush({ success: true, data: { themes: [], levels: [], mistakes: 2 } });
    expect((await options).mistakes).toBe(2);

    const start = firstValueFrom(api.start({ scope: 'theme', theme_id: 't1', level: 'a1' }));
    const startRequest = http.expectOne('/api/practice/sessions');
    expect(startRequest.request.method).toBe('POST');
    expect(startRequest.request.body).toEqual({ scope: 'theme', theme_id: 't1', level: 'a1' });
    startRequest.flush({ success: true, data: { cards: [] } });
    await start;

    const answer = firstValueFrom(api.answer('c1', 'hard', 4, 2500));
    const answerRequest = http.expectOne('/api/practice/cards/c1/answer');
    expect(answerRequest.request.body).toEqual({ rating: 'hard', reps: 4, duration_ms: 2500 });
    answerRequest.flush({ success: true, data: { state: 'review', due: '2026-03-12T10:00:00Z' } });
    expect((await answer).state).toBe('review');
  });

  it('transforme un refus en ApiError', async () => {
    const answer = firstValueFrom(api.answer('c1', 'good', 0, null));
    http.expectOne('/api/practice/cards/c1/answer').flush(
      { success: false, error_code: 'study.card_not_due' },
      { status: 409, statusText: 'Conflict' },
    );
    await expect(answer).rejects.toEqual(expect.objectContaining({ code: 'study.card_not_due' }));
    await expect(answer).rejects.toBeInstanceOf(ApiError);
  });
});
