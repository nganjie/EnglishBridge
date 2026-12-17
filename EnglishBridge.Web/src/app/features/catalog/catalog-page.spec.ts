import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CatalogDomainDto } from '../../core/api/content-models';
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
    http.expectOne('/api/domains').flush(ok(CATALOG));
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toContain('Parcours');
    expect(element.querySelector('.header__subtitle')?.textContent).toBe('1 domaine · 2 thèmes');
    expect(element.querySelector('h2')?.textContent).toContain('Relations humaines');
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
    http.expectOne('/api/domains').error(new ProgressEvent('error'), { status: 0 });
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain("L'API ne répond pas.");
    element.querySelector<HTMLButtonElement>('app-error-state button')!.click();
    await fixture.whenStable();

    http.expectOne('/api/domains').flush(ok(CATALOG));
    await fixture.whenStable();
    expect(element.querySelector('a.theme-card')).not.toBeNull();
  });
});
