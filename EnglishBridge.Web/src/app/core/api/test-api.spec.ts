import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiError } from './api-error';
import { TestApi } from './test-api';

describe('TestApi', () => {
  let api: TestApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(TestApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lit l’état du test d’un thème, le démarre, répond et termine', async () => {
    const status = firstValueFrom(api.themeStatus('t1', 'a1'));
    http.expectOne((r) => r.url === '/api/themes/t1/test' && r.params.get('level') === 'a1').flush({ success: true, data: { available: true } });
    expect((await status).available).toBe(true);

    const start = firstValueFrom(api.startThemeTest('t1', 'a1'));
    const startRequest = http.expectOne('/api/themes/t1/test');
    expect(startRequest.request.method).toBe('POST');
    expect(startRequest.request.body).toEqual({ level: 'a1' });
    startRequest.flush({ success: true, data: { id: 'x' } });
    await start;

    const answer = firstValueFrom(api.answer('x', 2, 'aunt'));
    const answerRequest = http.expectOne('/api/tests/x/answers/2');
    expect(answerRequest.request.method).toBe('PUT');
    expect(answerRequest.request.body).toEqual({ answer: 'aunt' });
    answerRequest.flush({ success: true, data: { index: 2, result: null } });
    await answer;

    const finish = firstValueFrom(api.finish('x'));
    http.expectOne('/api/tests/x/finish').flush({ success: true, data: { id: 'x', score: 80 } });
    expect((await finish).score).toBe(80);
  });

  it('envoie le fuseau pour le mini-quiz et corrige un exercice de mini-cours', async () => {
    const quiz = firstValueFrom(api.startQuiz());
    http.expectOne((r) => r.url === '/api/study/quiz' && r.params.has('tz')).flush({ success: true, data: { id: 'q' } });
    await quiz;

    const skip = firstValueFrom(api.skipQuiz());
    http.expectOne((r) => r.url === '/api/study/quiz/skip' && r.params.has('tz')).flush({ success: true, data: {} });
    await skip;

    const check = firstValueFrom(api.checkExercise('e1', 'is'));
    const checkRequest = http.expectOne('/api/exercises/e1/check');
    expect(checkRequest.request.body).toEqual({ answer: 'is' });
    checkRequest.flush({ success: true, data: { correct: true, expected: 'is', explanation: null } });
    expect((await check).correct).toBe(true);

    const exercises = firstValueFrom(api.lessonExercises('l1'));
    http.expectOne('/api/lessons/l1/exercises').flush({ success: true, data: [] });
    expect(await exercises).toEqual([]);
  });

  it('transforme un refus en ApiError', async () => {
    const start = firstValueFrom(api.startThemeTest('t1', 'a1'));
    http.expectOne('/api/themes/t1/test').flush({ success: false, error_code: 'test.not_available' }, { status: 409, statusText: 'Conflict' });
    await expect(start).rejects.toEqual(expect.objectContaining({ code: 'test.not_available' }));
    expect(ApiError).toBeDefined();
  });
});
