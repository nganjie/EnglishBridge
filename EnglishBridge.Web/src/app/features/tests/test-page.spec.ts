import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { QuestionDto, TestAttemptDto } from '../../core/api/test-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { TestPage } from './test-page';
import { TestsModule } from './tests-module';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const question = (index: number, prompt: string): QuestionDto => ({
  index,
  format: 'typed',
  source: 'item_produce',
  prompt,
  hint: null,
  options: [],
  exercise_type: null,
  direction: null,
});

const ATTEMPT: TestAttemptDto = {
  id: 'x1',
  kind: 'theme_end',
  theme_id: 't1',
  theme_name: 'Famille',
  level: 'a1',
  questions: [question(0, 'tante'), question(1, 'oncle'), question(2, 'cousin')],
  answers: [null, null, null],
  started_at: '2026-12-18T10:00:00Z',
  completed_at: null,
  score: null,
  passed: false,
  results: null,
};

describe('TestPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let confirms = 0;

  beforeEach(async () => {
    confirms = 0;
    TestBed.configureTestingModule({
      imports: [TestsModule],
      providers: [
        provideRouter([{ path: 'tests/:id', component: TestPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ConfirmService, useValue: { confirm: () => (confirms++, of(true)) } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  async function open(attempt: TestAttemptDto): Promise<HTMLElement> {
    await harness.navigateByUrl('/tests/x1');
    http.expectOne('/api/tests/x1').flush(ok(attempt));
    await harness.fixture.whenStable();
    return harness.routeNativeElement!;
  }

  async function type(root: HTMLElement, value: string): Promise<void> {
    const input = root.querySelector('input')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await harness.fixture.whenStable();
    root.querySelector<HTMLButtonElement>('.question__submit')!.click();
  }

  it('reprend à la première question sans réponse et enregistre chaque réponse', async () => {
    const root = await open({ ...ATTEMPT, answers: ['aunt', null, null] });
    expect(root.querySelector('.test__position')?.textContent).toContain('Question 2 / 3');
    expect(root.querySelector('.question__prompt')?.textContent).toContain('oncle');

    await type(root, 'uncle');
    const request = http.expectOne('/api/tests/x1/answers/1');
    expect(request.request.body).toEqual({ answer: 'uncle' });
    request.flush(ok({ index: 1, result: null }));
    await harness.fixture.whenStable();
    expect(root.querySelector('.question__prompt')?.textContent).toContain('cousin');

    root.querySelector<HTMLButtonElement>('.test__previous')!.click();
    await harness.fixture.whenStable();
    expect(root.querySelector('input')!.value).toBe('uncle');
  });

  it('demande confirmation s’il reste des questions, puis montre la note et les erreurs', async () => {
    const root = await open(ATTEMPT);
    root.querySelector<HTMLButtonElement>('.test__finish')!.click();
    expect(confirms).toBe(1);

    http.expectOne('/api/tests/x1/finish').flush(
      ok({
        ...ATTEMPT,
        answers: ['aunt', null, 'cosin'],
        completed_at: '2026-12-18T10:05:00Z',
        score: 33,
        passed: false,
        results: [
          { index: 0, answer: 'aunt', correct: true, expected: 'aunt', explanation: null },
          { index: 1, answer: null, correct: false, expected: 'uncle', explanation: null },
          { index: 2, answer: 'cosin', correct: false, expected: 'cousin', explanation: 'Attention à l’orthographe.' },
        ],
      }),
    );
    await harness.fixture.whenStable();

    expect(root.querySelector('.result__title')?.textContent).toContain('Pas encore');
    expect(root.querySelector('.result__summary')?.textContent).toContain('1 bonne réponse sur 3');
    expect(root.querySelectorAll('.mistake')).toHaveLength(2);
    expect(root.querySelector('.mistake__none')?.textContent).toContain('Sans réponse');
    expect(root.querySelector('.mistake__explanation')?.textContent).toContain('orthographe');

    root.querySelector<HTMLButtonElement>('.result__retake')!.click();
    const retake = http.expectOne('/api/themes/t1/test');
    expect(retake.request.body).toEqual({ level: 'a1' });
    retake.flush(ok({ ...ATTEMPT, id: 'x2' }));
    await harness.fixture.whenStable();
    http.expectOne('/api/tests/x2').flush(ok({ ...ATTEMPT, id: 'x2' }));
  });

  it('termine sans confirmation après la dernière réponse', async () => {
    const root = await open({ ...ATTEMPT, answers: ['aunt', 'uncle', null] });
    await type(root, 'cousin');
    http.expectOne('/api/tests/x1/answers/2').flush(ok({ index: 2, result: null }));
    await harness.fixture.whenStable();
    expect(confirms).toBe(0);
    http.expectOne('/api/tests/x1/finish').flush(
      ok({ ...ATTEMPT, completed_at: '2026-12-18T10:05:00Z', score: 100, passed: true, results: [] }),
    );
    await harness.fixture.whenStable();
    expect(root.querySelector('.result__title')?.textContent).toContain('Test réussi');
  });

  it('positionnement : un palier terminé enchaîne sur le suivant sans montrer ses erreurs', async () => {
    const step = { ...ATTEMPT, kind: 'placement' as const, theme_id: null, theme_name: null, answers: ['aunt', 'uncle', null] };
    const root = await open(step);
    expect(root.querySelector('.test__crumb')?.textContent).toContain('Positionnement · A1');
    await type(root, 'cousin');
    http.expectOne('/api/tests/x1/answers/2').flush(ok({ index: 2, result: null }));
    await harness.fixture.whenStable();
    http.expectOne('/api/tests/x1/finish').flush(ok({ ...step, completed_at: '2026-12-18T10:05:00Z', score: 100, passed: true, results: [] }));
    await harness.fixture.whenStable();

    const next = http.expectOne('/api/placement');
    expect(next.request.body).toEqual({ restart: false });
    next.flush(ok({ available: true, status: 'in_progress', attempt_id: 'x2', steps: [], result: null }));
    await harness.fixture.whenStable();
    http.expectOne('/api/tests/x2').flush(ok({ ...step, id: 'x2', level: 'a2', answers: [null, null, null] }));
    await harness.fixture.whenStable();
    expect(root.querySelector('.result__title')).toBeNull();
    expect(harness.routeNativeElement!.querySelector('.test__crumb')?.textContent).toContain('Positionnement · A2');
  });

  it('test de niveau : « Repasser le test » relance le test du niveau', async () => {
    const level = { ...ATTEMPT, kind: 'level' as const, theme_id: null, theme_name: null, completed_at: '2026-12-18T10:05:00Z', score: 60, results: [] };
    const root = await open(level);
    expect(root.querySelector('.result__summary')?.textContent).toContain('Niveau A1');
    expect(root.querySelector('.result__back')?.getAttribute('href')).toBe('/tests');

    root.querySelector<HTMLButtonElement>('.result__retake')!.click();
    http.expectOne('/api/levels/a1/test').flush(ok({ ...level, id: 'x2', completed_at: null }));
    await harness.fixture.whenStable();
    http.expectOne('/api/tests/x2').flush(ok({ ...level, id: 'x2', completed_at: null }));
  });

  it('affiche « introuvable » pour un test d’un autre apprenant', async () => {
    await harness.navigateByUrl('/tests/x1');
    http.expectOne('/api/tests/x1').flush({ success: false, error_code: 'test.not_found' }, { status: 404, statusText: 'Not Found' });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement!.textContent).toContain('Test introuvable');
  });
});
