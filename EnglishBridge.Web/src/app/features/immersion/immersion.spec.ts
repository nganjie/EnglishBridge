import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ResourceDto, ResourceSummaryDto, SavedWordDto } from '../../core/api/immersion-models';
import { LEARNER_NAV } from '../../layout/nav-items';
import { ImmersionModule } from './immersion-module';
import { ImmersionPage } from './immersion-page';
import { ResourcePage } from './resource-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const SUMMARY: ResourceSummaryDto = {
  id: 'r1',
  theme_id: 't1',
  theme_name: 'Voyages',
  level: 'a2',
  kind: 'podcast',
  title: 'Holiday plans',
  source_name: 'BBC Learning English',
  summary: 'Deux amis parlent de leurs vacances.',
  duration_minutes: 6,
  has_text: true,
};

const RESOURCE: ResourceDto = {
  id: 'r1',
  theme_id: 't1',
  theme_name: 'Voyages',
  level: 'a2',
  kind: 'podcast',
  title: 'Holiday plans',
  source_name: 'BBC Learning English',
  summary: 'Deux amis parlent de leurs vacances.',
  duration_minutes: 6,
  url: 'https://www.bbc.co.uk/learningenglish/holiday',
  text: 'We booked a cheap flight. The hotel was lovely!',
  version: 3,
};

const WORD: SavedWordDto = {
  id: 'w1',
  word: 'cheap',
  sentence: 'We booked a cheap flight.',
  resource_id: 'r1',
  resource_title: 'Holiday plans',
  item_id: 'i1',
  item_english: 'cheap',
  item_french: 'bon marché',
  created_at: '2026-12-19T10:00:00Z',
};

describe('Immersion', () => {
  let http: HttpTestingController;

  async function setup(id: string | null = null): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [ImmersionModule],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap(id ? { id } : {}) } } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  }

  afterEach(() => http?.verify());

  it('est dans le menu latéral', () => {
    expect(LEARNER_NAV.find((n) => n.link === '/immersion')?.sidebarOnly).toBe(true);
  });

  describe('liste', () => {
    let fixture: ComponentFixture<ImmersionPage>;
    let element: HTMLElement;

    beforeEach(async () => {
      await setup();
      fixture = TestBed.createComponent(ImmersionPage);
      element = fixture.nativeElement as HTMLElement;
      fixture.detectChanges();
    });

    it('montre les ressources et les mots gardés, et filtre par niveau', async () => {
      http.expectOne((r) => r.url === '/api/immersion/resources' && !r.params.has('level')).flush(ok([SUMMARY]));
      http.expectOne('/api/immersion/words').flush(ok([WORD, { ...WORD, id: 'w2', word: 'lovely', item_id: null, item_english: null, item_french: null }]));
      await fixture.whenStable();

      const link = element.querySelector<HTMLAnchorElement>('.resource')!;
      expect(link.getAttribute('href')).toBe('/immersion/r1');
      expect(link.textContent).toContain('Holiday plans');
      expect(link.textContent).toContain('Podcast · A2 · Voyages · 6 min · BBC Learning English');
      const states = [...element.querySelectorAll('.word__state')].map((w) => w.textContent!.trim());
      expect(states).toEqual(['En révision', 'Bientôt ajouté']);
      expect(element.querySelector('.word__fr')!.textContent).toBe('bon marché');

      const b1 = [...element.querySelectorAll<HTMLButtonElement>('.levels button')].find((b) => b.textContent!.trim() === 'B1')!;
      b1.click();
      fixture.detectChanges();
      http.expectOne((r) => r.url === '/api/immersion/resources' && r.params.get('level') === 'b1').flush(ok([]));
      await fixture.whenStable();
      expect(element.textContent).toContain('Aucune ressource pour l’instant');
    });

    it('retire un mot gardé', async () => {
      http.expectOne((r) => r.url === '/api/immersion/resources').flush(ok([]));
      http.expectOne('/api/immersion/words').flush(ok([WORD]));
      await fixture.whenStable();

      element.querySelector<HTMLButtonElement>('.word__remove')!.click();
      http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/immersion/words/w1').flush(ok(null));
      await fixture.whenStable();

      expect(element.querySelector('.word')).toBeNull();
    });
  });

  describe('ressource', () => {
    let fixture: ComponentFixture<ResourcePage>;
    let element: HTMLElement;

    beforeEach(async () => {
      await setup('r1');
      fixture = TestBed.createComponent(ResourcePage);
      element = fixture.nativeElement as HTMLElement;
      fixture.detectChanges();
      http.expectOne('/api/immersion/resources/r1').flush(ok(RESOURCE));
      http.expectOne('/api/immersion/words').flush(ok([{ ...WORD, word: 'lovely' }]));
      await fixture.whenStable();
    });

    const wordButton = (text: string) =>
      [...element.querySelectorAll<HTMLButtonElement>('button.word')].find((b) => b.textContent === text)!;

    it('ouvre la source dans un nouvel onglet et rend chaque mot cliquable', () => {
      const open = element.querySelector<HTMLAnchorElement>('.open')!;
      expect(open.href).toBe('https://www.bbc.co.uk/learningenglish/holiday');
      expect(open.target).toBe('_blank');
      expect(open.rel).toContain('noopener');
      expect(open.textContent).toContain('Écouter sur BBC Learning English');
      expect([...element.querySelectorAll('button.word')].map((b) => b.textContent)).toEqual([
        'We', 'booked', 'a', 'cheap', 'flight', 'The', 'hotel', 'was', 'lovely',
      ]);
      expect(element.querySelector('.text__paragraph')!.textContent).toBe('We booked a cheap flight. The hotel was lovely!');
      expect(wordButton('lovely').dataset['saved']).toBe('true');
    });

    it('garde le mot cliqué avec sa phrase et dit qu’il part en révision', async () => {
      wordButton('cheap').click();
      fixture.detectChanges();

      expect(wordButton('cheap').getAttribute('aria-pressed')).toBe('true');
      expect(element.querySelector('.panel__sentence')!.textContent).toBe('We booked a cheap flight.');
      element.querySelector<HTMLButtonElement>('.panel__keep')!.click();
      const request = http.expectOne((r) => r.method === 'POST' && r.url === '/api/immersion/words');
      expect(request.request.body).toEqual({ word: 'cheap', sentence: 'We booked a cheap flight.', resource_id: 'r1' });
      request.flush(ok(WORD));
      await fixture.whenStable();

      expect(element.querySelector('.panel__done')!.textContent).toContain('bon marché : dans tes révisions.');
      expect(wordButton('cheap').dataset['saved']).toBe('true');
    });

    it('dit qu’un mot hors du parcours attend d’y être ajouté', async () => {
      wordButton('hotel').click();
      fixture.detectChanges();
      element.querySelector<HTMLButtonElement>('.panel__keep')!.click();
      http
        .expectOne((r) => r.method === 'POST' && r.url === '/api/immersion/words')
        .flush(ok({ ...WORD, word: 'hotel', item_id: null, item_english: null, item_french: null }));
      await fixture.whenStable();

      expect(element.querySelector('.panel__done')!.textContent).toContain('Gardé dans « Mes mots »');
    });
  });
});
