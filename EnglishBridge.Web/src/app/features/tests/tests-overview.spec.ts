import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { CefrLevel } from '../../core/api/content-models';
import { LevelTestStatusDto, PlacementDto, TestsOverviewDto } from '../../core/api/test-models';
import { TestPage } from './test-page';
import { TestsModule } from './tests-module';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const level = (code: CefrLevel, patch: Partial<LevelTestStatusDto> = {}): LevelTestStatusDto => ({
  level: code,
  theme_count: 0,
  validated_themes: 0,
  below_start: false,
  available: false,
  best_score: null,
  passed: false,
  in_progress_id: null,
  ...patch,
});

const NONE: PlacementDto = { available: true, status: 'none', attempt_id: null, steps: [], result: null };

describe('Tests et positionnement', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [TestsModule],
      providers: [
        // Les routes du module (« », « positionnement », « :id ») sont servies à la racine ; « tests/:id » reçoit les redirections.
        provideRouter([{ path: 'tests/:id', component: TestPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  async function go(url: string, api: string, data: unknown): Promise<HTMLElement> {
    await harness.navigateByUrl(url);
    http.expectOne(api).flush(ok(data));
    await harness.fixture.whenStable();
    return harness.routeNativeElement!;
  }

  const texts = (root: HTMLElement, selector: string) => Array.from(root.querySelectorAll(selector)).map((e) => e.textContent?.trim());

  it('montre le positionnement et l’état de chaque niveau, et lance un test ouvert', async () => {
    const overview: TestsOverviewDto = {
      starting_level: 'a2',
      placement: { ...NONE, status: 'done', result: 'a2' },
      levels: [
        level('a1', { below_start: true, theme_count: 3 }),
        level('a2', { theme_count: 4, validated_themes: 4, available: true }),
        level('b1', { theme_count: 3, validated_themes: 1 }),
        level('b2', { theme_count: 2, passed: true, best_score: 88, available: true }),
        level('c1'),
        level('c2'),
      ],
    };
    const root = await go('/', '/api/tests/overview', overview);

    expect(root.querySelector('.placement__title')?.textContent).toContain('Niveau retenu : A2');
    expect(root.querySelector('.placement')?.getAttribute('href')).toBe('/tests/positionnement');
    expect(texts(root, '.level__status')).toEqual([
      'Sous ton niveau de départ',
      'Tous les thèmes sont validés',
      'Encore 2 thèmes à valider',
      'Validé (88 %)',
      'Pas encore de contenu',
      'Pas encore de contenu',
    ]);
    expect(texts(root, '.level__start')).toEqual(['Passer le test', 'Repasser']);

    root.querySelector<HTMLButtonElement>('.level__start')!.click();
    http.expectOne('/api/levels/a2/test').flush(ok({ id: 'l1' }));
    await harness.fixture.whenStable();
    http.expectOne('/api/tests/l1');
  });

  it('après l’inscription, propose le test ou le niveau choisi, puis ouvre le premier palier', async () => {
    const root = await go('/positionnement?bienvenue=1', '/api/placement', NONE);

    expect(root.querySelector('.placement__title')?.textContent).toContain('Bienvenue');
    expect(root.querySelector('.placement__skip')?.getAttribute('href')).toBe('/');

    root.querySelector<HTMLButtonElement>('.placement__go')!.click();
    const start = http.expectOne('/api/placement');
    expect(start.request.method).toBe('POST');
    expect(start.request.body).toEqual({ restart: false });
    start.flush(ok({ ...NONE, status: 'in_progress', attempt_id: 'p1' }));
    await harness.fixture.whenStable();
    http.expectOne('/api/tests/p1');
  });

  it('série terminée : niveau retenu, score par palier, et « Refaire le test »', async () => {
    const done: PlacementDto = {
      available: true,
      status: 'done',
      attempt_id: null,
      result: 'b1',
      steps: [
        { attempt_id: 's1', level: 'a1', score: 92, passed: true, completed: true },
        { attempt_id: 's2', level: 'a2', score: 85, passed: true, completed: true },
        { attempt_id: 's3', level: 'b1', score: 60, passed: false, completed: true },
      ],
    };
    const root = await go('/positionnement', '/api/placement', done);

    expect(root.querySelector('.placement__title')?.textContent).toContain('B1 · Intermédiaire');
    expect(texts(root, '.step__score')).toEqual(['92 %', '85 %', '60 %']);

    root.querySelector<HTMLButtonElement>('.placement__again')!.click();
    const restart = http.expectOne('/api/placement');
    expect(restart.request.body).toEqual({ restart: true });
    restart.flush(ok({ ...NONE, status: 'in_progress', attempt_id: 'p9' }));
    await harness.fixture.whenStable();
    http.expectOne('/api/tests/p9');
  });
});
