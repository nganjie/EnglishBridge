import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CatalogDomainDto } from '../../core/api/content-models';
import { StudyCountsDto } from '../../core/api/study-models';
import { CatalogModule } from './catalog-module';
import { CatalogPage } from './catalog-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const CATALOG: CatalogDomainDto[] = [
  {
    id: 'd1',
    name: 'Relations humaines',
    themes: [
      {
        id: 't1',
        name: 'Famille et relations',
        description: 'Parler de sa famille',
        item_counts: [
          { level: 'a1', count: 12 },
          { level: 'a2', count: 3 },
        ],
        lesson_counts: [{ level: 'b1', count: 1 }],
      },
      { id: 't2', name: 'Amitié', description: null, item_counts: [], lesson_counts: [] },
    ],
  },
];

const COUNTS: StudyCountsDto = { due: 4, new_remaining: 10, reviewed: 0, correct: 0, new_seen: 0 };

const SUMMARY = { current_streak: 4, studied_today: true, acquired_items: 12 };

function flushSession(http: HttpTestingController, counts: StudyCountsDto | null, summary: typeof SUMMARY | null = SUMMARY): void {
  const progress = http.expectOne((r) => r.url === '/api/progress/summary');
  if (summary) {
    progress.flush(ok(summary));
  } else {
    progress.error(new ProgressEvent('error'), { status: 0 });
  }

  const request = http.expectOne((r) => r.url === '/api/study/session');
  if (counts) {
    request.flush(ok({ counts, step: { kind: 'done', item: null, card: null, lesson: null } }));
  } else {
    request.error(new ProgressEvent('error'), { status: 0 });
  }
}

describe('CatalogPage', () => {
  let fixture: ComponentFixture<CatalogPage>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CatalogModule],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CatalogPage);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('affiche domaines, thèmes, niveaux et nombres ; un thème vide n’est pas cliquable', async () => {
    flushSession(http, COUNTS);
    http.expectOne('/api/domains').flush(ok(CATALOG));
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toContain('Parcours');
    expect(element.querySelector('.header__subtitle')?.textContent).toBe('1 domaine · 2 thèmes');
    expect(element.querySelector('.domain__title')?.textContent).toContain('Relations humaines');
    const link = element.querySelector<HTMLAnchorElement>('a.theme-card')!;
    expect(link.getAttribute('href')).toBe('/themes/t1');
    expect(link.textContent).toContain('Famille et relations');
    expect(Array.from(link.querySelectorAll('.theme-card__level')).map((l) => l.textContent?.trim())).toEqual(['A1', 'A2', 'B1']);
    expect(link.textContent).toContain('15 éléments');
    expect(link.textContent).toContain('1 mini-cours');

    const empty = element.querySelector('div.theme-card')!;
    expect(empty.getAttribute('aria-disabled')).toBe('true');
    expect(empty.textContent).toContain('Amitié');
    expect(empty.textContent).toContain('Bientôt');
  });

  it('filtre les thèmes par niveau et transmet le niveau au thème', async () => {
    flushSession(http, COUNTS);
    http.expectOne('/api/domains').flush(ok(CATALOG));
    await fixture.whenStable();

    const filters = Array.from(element.querySelectorAll<HTMLButtonElement>('.catalog__levels button'));
    expect(filters.map((b) => b.textContent?.trim())).toEqual(['Tous', 'A1', 'A2', 'B1']);
    filters[2].click();
    await fixture.whenStable();

    const cards = element.querySelectorAll('.theme-card');
    expect(cards.length).toBe(1);
    expect(cards[0].getAttribute('href')).toBe('/themes/t1?level=a2');
    expect(cards[0].textContent).toContain('3 éléments');
    expect(filters[2].getAttribute('aria-pressed')).toBe('true');
  });

  it('propose de réessayer quand l’API ne répond pas', async () => {
    flushSession(http, null);
    http.expectOne('/api/domains').error(new ProgressEvent('error'), { status: 0 });
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain("L'API ne répond pas.");
    element.querySelector<HTMLButtonElement>('app-error-state button')!.click();
    await fixture.whenStable();

    http.expectOne('/api/domains').flush(ok(CATALOG));
    await fixture.whenStable();
    expect(element.querySelector('a.theme-card')).not.toBeNull();
  });

  describe('bandeau « Session du jour »', () => {
    const banner = () => element.querySelector('app-session-banner')!;

    beforeEach(() => http.expectOne('/api/domains').flush(ok(CATALOG)));

    it('montre ce qui attend et propose de commencer', async () => {
      flushSession(http, COUNTS);
      await fixture.whenStable();

      expect(banner().textContent).toContain('4 à réviser');
      expect(banner().textContent).toContain('10 nouveaux');
      const action = banner().querySelector<HTMLAnchorElement>('.banner__action')!;
      expect(action.getAttribute('href')).toBe('/session');
      expect(action.textContent).toContain('Commencer');
    });

    it('propose de reprendre une session entamée', async () => {
      flushSession(http, { ...COUNTS, reviewed: 3 });
      await fixture.whenStable();

      expect(banner().querySelector('.banner__action')?.textContent).toContain('Reprendre');
    });

    it('indique qu’il n’y a rien à réviser, ou que la session est terminée', async () => {
      flushSession(http, { ...COUNTS, due: 0, new_remaining: 0 });
      await fixture.whenStable();
      expect(banner().textContent).toContain("Rien à réviser aujourd'hui.");
      expect(banner().querySelector('.banner__action')).toBeNull();
    });

    it('affiche la série et les mots acquis', async () => {
      flushSession(http, COUNTS);
      await fixture.whenStable();
      expect(banner().textContent).toContain('4 jours d’affilée');
      expect(banner().querySelector('a[href="/progression"]')?.textContent).toContain('12 mots acquis');
      expect(banner().querySelector('.banner__stat[data-active]')).not.toBeNull();
    });

    it('cache seulement la série quand le résumé échoue', async () => {
      flushSession(http, COUNTS, null);
      await fixture.whenStable();
      expect(banner().querySelector('.banner__progress')).toBeNull();
      expect(banner().textContent).toContain('4 à réviser');
    });

    it('disparaît si la session ne se charge pas', async () => {
      flushSession(http, null);
      await fixture.whenStable();
      expect(banner().querySelector('.banner')).toBeNull();
    });
  });
});
