import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { CatalogDomainDto, ItemDto, LessonDto } from '../../core/api/content-models';
import { ThemeProgressDto } from '../../core/api/study-models';
import { SPEECH_PLATFORM } from '../../core/audio/speech-platform';
import { FakeSpeechPlatform } from '../../core/audio/speech-testing';
import { ThemeModule } from './theme-module';
import { ThemePage } from './theme-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const CATALOG: CatalogDomainDto[] = [
  {
    id: 'd1',
    name: 'Relations humaines',
    themes: [{ id: 't1', name: 'Famille et relations', description: null, item_counts: [], lesson_counts: [] }],
  },
];

function item(id: string, english: string, level: ItemDto['level'], examples = 1): ItemDto {
  return {
    id,
    theme_id: 't1',
    level,
    type: 'word',
    english,
    french: 'traduction',
    phonetic: '/ˈtest/',
    human_audio_url: null,
    pronunciation_check_needed: false,
    status: 'validated',
    source: 'manual',
    notes: null,
    examples: Array.from({ length: examples }, (_, i) => ({ english: `${english} example ${i}.`, french: 'Exemple.' })),
    version: 1,
    updated_at: '2026-12-17T00:00:00Z',
  };
}

const LESSON: LessonDto = {
  id: 'l1',
  theme_id: 't1',
  level: 'a2',
  title: 'Have got',
  summary_en: 'Use have got for family.',
  summary_fr: 'Have got pour la famille.',
  explanation_en: 'Explanation.',
  explanation_fr: 'Explication.',
  examples: [{ english: 'I have got two sisters.', french: "J'ai deux sœurs." }],
  pitfalls: [],
  status: 'validated',
  source: 'manual',
  version: 1,
  updated_at: '2026-12-17T00:00:00Z',
} as LessonDto;

describe('ThemePage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let platform: FakeSpeechPlatform;

  beforeEach(async () => {
    localStorage.clear();
    platform = new FakeSpeechPlatform();
    TestBed.configureTestingModule({
      imports: [ThemeModule],
      providers: [
        provideRouter([
          { path: 'themes/:id', component: ThemePage },
          { path: 'session', children: [] },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SPEECH_PLATFORM, useValue: platform },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  async function open(url: string, items: ItemDto[], lessons: LessonDto[] = [], progress: ThemeProgressDto | null = null): Promise<HTMLElement> {
    await harness.navigateByUrl(url);
    http.expectOne('/api/domains').flush(ok(CATALOG));
    http.expectOne('/api/themes/t1/items').flush(ok(items));
    http.expectOne('/api/themes/t1/lessons').flush(ok(lessons));
    const progressRequest = http.expectOne('/api/themes/t1/progress');
    if (progress) {
      progressRequest.flush(ok(progress));
    } else {
      progressRequest.flush({ success: false, error_code: 'server.unexpected' }, { status: 500, statusText: 'Error' });
    }

    await harness.fixture.whenStable();
    return harness.routeNativeElement!;
  }

  const texts = (root: HTMLElement, selector: string) => Array.from(root.querySelectorAll(selector)).map((e) => e.textContent?.trim());

  it('montre le premier niveau présent, puis le niveau choisi, mémorisé dans l’URL', async () => {
    const root = await open('/themes/t1', [item('i1', 'mother', 'a2'), item('i2', 'grandmother', 'b1')], [LESSON]);

    expect(root.querySelector('h1')?.textContent).toContain('Famille et relations');
    expect(texts(root, '.theme__levels button')).toEqual(['A2', 'B1']);
    expect(texts(root, '.item__english')).toEqual(['mother']);

    (root.querySelectorAll<HTMLButtonElement>('.theme__levels button')[1]).click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/themes/t1?level=b1');
    expect(texts(root, '.item__english')).toEqual(['grandmother']);
  });

  it('affiche les mini-cours du niveau dans leur onglet, avec écoute des exemples', async () => {
    const root = await open('/themes/t1?level=a2', [item('i1', 'mother', 'a2')], [LESSON]);

    expect(texts(root, '[role="tab"] .theme__count')).toEqual(['1', '1']);
    root.querySelector<HTMLButtonElement>('#tab-lessons')!.click();
    await harness.fixture.whenStable();

    expect(root.querySelector('app-lesson-preview')?.textContent).toContain('Have got');
    root.querySelector<HTMLButtonElement>('app-lesson-preview li app-listen-buttons button')!.click();
    expect(platform.spoken.at(-1)?.text).toBe('I have got two sisters.');
  });

  it('déplie les exemples d’un élément et les lit', async () => {
    const root = await open('/themes/t1', [item('i1', 'mother', 'a1', 2)]);

    expect(root.querySelector('.item__examples')).toBeNull();
    const toggle = root.querySelector<HTMLButtonElement>('.item__toggle')!;
    expect(toggle.textContent).toContain('2 exemples');
    toggle.click();
    await harness.fixture.whenStable();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(texts(root, '.item__examples li').length).toBe(2);
    root.querySelector<HTMLButtonElement>('.item__head app-listen-buttons button')!.click();
    expect(platform.spoken.at(-1)?.text).toBe('mother');
  });

  it('signale un thème introuvable', async () => {
    await harness.navigateByUrl('/themes/t9');
    http.expectOne('/api/domains').flush(ok(CATALOG));
    http.expectOne('/api/themes/t9/items').flush({ success: false, error_code: 'content.not_found' }, { status: 404, statusText: 'Not Found' });
    // forkJoin annule les autres requêtes dès que celle des éléments échoue.
    http.match('/api/themes/t9/lessons');
    http.match('/api/themes/t9/progress');
    await harness.fixture.whenStable();

    expect(harness.routeNativeElement!.querySelector('[role="alert"]')?.textContent).toContain("Ce thème n'existe pas");
  });

  it('montre l’état de chaque mot et propose d’apprendre le niveau, qui devient le thème en cours', async () => {
    const root = await open('/themes/t1', [item('i1', 'mother', 'a2'), item('i2', 'father', 'a2')], [], {
      theme_id: 't1',
      is_focus: false,
      focus_level: null,
      items: [
        { item_id: 'i1', state: 'acquired' },
        { item_id: 'i2', state: 'new' },
      ],
    });

    expect(Array.from(root.querySelectorAll('app-state-chip')).map((c) => c.textContent?.trim())).toEqual(['Acquis', 'Nouveau']);
    const learn = root.querySelector<HTMLButtonElement>('.theme__learn')!;
    expect(learn.textContent).toContain('Apprendre ce niveau');

    learn.click();
    const focus = http.expectOne('/api/study/focus');
    expect(focus.request.body).toEqual({ theme_id: 't1', level: 'a2' });
    focus.flush(ok({ theme_id: 't1', level: 'a2' }));
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/session');
  });

  it('sans mot jamais vu, ou sans progression lisible, ne propose pas d’apprendre le niveau', async () => {
    const all = await open('/themes/t1', [item('i1', 'mother', 'a2')], [], {
      theme_id: 't1',
      is_focus: true,
      focus_level: 'a2',
      items: [{ item_id: 'i1', state: 'learning' }],
    });
    expect(all.querySelector('.theme__learn')).toBeNull();
  });

  it('reste consultable si la progression ne se charge pas', async () => {
    const root = await open('/themes/t1', [item('i1', 'mother', 'a2')]);

    expect(root.querySelector('.item__english')?.textContent).toBe('mother');
    expect(root.querySelector('app-state-chip')).toBeNull();
    expect(root.querySelector('.theme__learn')).toBeNull();
  });
});
