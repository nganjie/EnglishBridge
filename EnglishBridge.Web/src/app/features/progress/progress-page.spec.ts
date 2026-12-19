import { WeeklyChallengesDto } from '../../core/api/challenge-models';
import { LearnerMistakesDto } from '../../core/api/mistake-models';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DashboardDto, DayCountDto, DomainProgressDto, PeriodStatsDto } from '../../core/api/progress-models';
import { LEARNER_NAV } from '../../layout/nav-items';
import { niceMax } from './progress-format';
import { ProgressModule } from './progress-module';
import { ProgressPage, buildStats } from './progress-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

function days(count: number, start: string, values: number[] = []): DayCountDto[] {
  const first = new Date(`${start}T00:00:00Z`).getTime();
  return Array.from({ length: count }, (_, i) => ({
    date: new Date(first + i * 86_400_000).toISOString().slice(0, 10),
    count: values[i] ?? 0,
  }));
}

const EMPTY_PERIOD: PeriodStatsDto = { cards_reviewed: 0, success_rate: null, new_items: 0, study_seconds: 0 };

const DASHBOARD: DashboardDto = {
  current_streak: 4,
  record_streak: 21,
  studied_today: true,
  standing: {
    current_level: 'a1',
    next_level: 'a2',
    next_level_percent: 46,
    levels: [
      { level: 'a1', item_count: 10, acquired_count: 9, percent: 90, status: 'acquired' },
      { level: 'a2', item_count: 13, acquired_count: 6, percent: 46, status: 'in_progress' },
      { level: 'b1', item_count: 0, acquired_count: 0, percent: 0, status: 'upcoming' },
      { level: 'b2', item_count: 0, acquired_count: 0, percent: 0, status: 'upcoming' },
      { level: 'c1', item_count: 0, acquired_count: 0, percent: 0, status: 'upcoming' },
      { level: 'c2', item_count: 0, acquired_count: 0, percent: 0, status: 'upcoming' },
    ],
  },
  week: {
    answers: 120,
    new_items: 14,
    newly_acquired: 6,
    study_seconds: 3600,
    days_studied: 5,
    focus_items: [
      { item_id: 'i1', english: 'aunt', french: 'tante', theme_id: 't1', theme_name: 'Famille', level: 'a1', errors: 3, lapses: 1, state: 'learning' },
    ],
  },
  current: { cards_reviewed: 582, success_rate: 87, new_items: 64, study_seconds: 24_000 },
  previous: { cards_reviewed: 493, success_rate: 83, new_items: 52, study_seconds: 21_900 },
  quiz_average: 75,
  cards_per_day: days(30, '2026-11-19', [3, 0, 12]),
  activity: days(81, '2026-09-28', [1]),
  words: { mastered: 40, acquired: 172, learning: 96, due: 31, new: 48 },
};

const DOMAINS: DomainProgressDto[] = [
  {
    domain_id: 'd1',
    name: 'Relations humaines',
    item_count: 23,
    acquired_count: 15,
    percent: 65,
    validated_themes: 1,
    themes: [
      { theme_id: 't1', name: 'Famille', item_count: 23, acquired_count: 15, percent: 65, levels: ['a1', 'a2'], validated_levels: ['a1'], next_level: 'a2' },
    ],
  },
];

const MISTAKES: LearnerMistakesDto = {
  total: 3,
  mistakes: [
    { id: 'm1', original: 'I am agree', correction: 'I agree', explanation: '« agree » est un verbe.', category: 'grammar', source: 'writing', occurrences: 3, last_seen_at: '2026-12-18T10:00:00Z' },
    { id: 'm2', original: 'actually', correction: 'currently', explanation: 'Faux ami : « actually » veut dire « en fait ».', category: null, source: 'conversation', occurrences: 1, last_seen_at: '2026-12-17T10:00:00Z' },
  ],
};

const CHALLENGES: WeeklyChallengesDto = {
  week_start: '2026-12-14',
  week_end: '2026-12-20',
  days_left: 2,
  last_week_completed: 1,
  challenges: [
    { kind: 'conversation', title: 'Converse : Demander son chemin', instructions: 'Tu cherches la gare.', target: 8, progress: 3, completed: false, available: true, level: 'a2', scenario_id: 'a2-1', prompt_id: null },
    { kind: 'writing', title: 'Écris : Ton dernier week-end', instructions: 'Raconte ton week-end.', target: 40, progress: 0, completed: false, available: true, level: 'a2', scenario_id: null, prompt_id: 'a2-1' },
    { kind: 'regularity', title: 'Pratique 5 jours', instructions: 'Un peu chaque jour.', target: 5, progress: 5, completed: true, available: true, level: 'a2', scenario_id: null, prompt_id: null },
  ],
};

describe('ProgressPage', () => {
  let fixture: ComponentFixture<ProgressPage>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProgressModule],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ProgressPage);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  async function render(
    dashboard: DashboardDto = DASHBOARD,
    challenges: WeeklyChallengesDto = CHALLENGES,
    mistakes: LearnerMistakesDto = MISTAKES,
  ): Promise<void> {
    http.expectOne((r) => r.url === '/api/progress/dashboard').flush(ok(dashboard));
    await fixture.whenStable();
    http.expectOne('/api/progress/domains').flush(ok(DOMAINS));
    http.expectOne((r) => r.url === '/api/progress/weak-items').flush(ok(dashboard.week.focus_items));
    http.expectOne((r) => r.url === '/api/challenges' && r.params.has('tz')).flush(ok(challenges));
    http.expectOne('/api/mistakes').flush(ok(mistakes));
    http
      .expectOne((r) => r.url === '/api/tests/history')
      .flush(ok({ meta: { offset: 0, limit: 20, total: 1 }, data: [{ id: 'r1', theme_id: 't1', theme_name: 'Famille', level: 'a1', completed_at: '2026-12-10T10:00:00Z', score: 85, passed: true }] }));
    await fixture.whenStable();
  }

  it('affiche la semaine, les chiffres clés avec leur évolution, la série et les niveaux', async () => {
    await render();

    const text = element.textContent ?? '';
    expect(text).toContain('4 jours d’affilée');
    expect(text).toContain('Cette semaine');
    expect(element.querySelectorAll('.week__day[data-done]').length).toBe(5);
    expect(text).toContain('582');
    expect(text).toContain('+18 %');
    expect(text).toContain('+4 pts');
    expect(text).toContain('+12');
    expect(text).toContain('6 h 40');
    expect(text).toContain('+35 min');
    expect(text).toContain('Niveau actuel · Débutant');
    expect(text).toContain('A2 couvert à 46 %');
    expect(text).toContain('Record : 21 jours d’affilée');
    expect(element.querySelector('app-empty-state')).toBeNull();
  });

  it('dessine l’histogramme avec son tableau équivalent et une infobulle au survol', async () => {
    await render();

    const bars = element.querySelectorAll<HTMLElement>('.chart__bar');
    expect(bars.length).toBe(30);
    expect(element.querySelectorAll('app-daily-chart tbody tr').length).toBe(30);
    expect(element.querySelector('app-daily-chart caption')?.textContent).toContain('Cartes révisées par jour');

    element.querySelectorAll<HTMLElement>('.chart__slot')[2].dispatchEvent(new MouseEvent('mouseenter'));
    await fixture.whenStable();
    expect(element.querySelector('.chart__tooltip')?.textContent).toContain('12 cartes');
  });

  it('déplie un domaine et mène au thème au niveau à travailler', async () => {
    await render();

    const toggle = element.querySelector<HTMLButtonElement>('.domain__toggle')!;
    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    toggle.click();
    await fixture.whenStable();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    const link = element.querySelector<HTMLAnchorElement>('.theme__link')!;
    expect(link.getAttribute('href')).toBe('/themes/t1?level=a2');
    expect(element.querySelector('.theme__level[data-validated]')?.textContent).toBe('A1');
  });

  it('liste les points faibles et l’historique des tests', async () => {
    await render();

    expect(element.querySelector('.item__english')?.textContent).toBe('aunt');
    expect(element.querySelector('.item__errors')?.textContent).toBe('3 erreurs');
    expect(element.querySelector('.test__theme')?.getAttribute('href')).toBe('/tests/r1');
    expect(element.querySelector('.test__result')?.textContent).toBe('Réussi');
  });

  it('invite un nouvel apprenant à faire sa première session', async () => {
    await render({ ...DASHBOARD, current_streak: 0, record_streak: 0, current: EMPTY_PERIOD, previous: EMPTY_PERIOD, quiz_average: null });

    expect(element.querySelector('app-empty-state')?.textContent).toContain('Ta progression commence ici');
    expect(element.querySelector('.stat__delta')).toBeNull();
  });

  it('montre les défis de la semaine, leur progression et la page où les relever', async () => {
    await render();

    const cards = Array.from(element.querySelectorAll('.challenge'));
    expect(cards.map((c) => c.querySelector('.challenge__title')?.textContent)).toEqual([
      'Converse : Demander son chemin',
      'Écris : Ton dernier week-end',
      'Pratique 5 jours',
    ]);
    expect(cards[0].querySelector('.challenge__progress')?.textContent).toBe('3 / 8 répliques');
    expect(cards[1].querySelector('a')?.getAttribute('href')).toBe('/ecrire?onglet=redaction&sujet=a2-1');
    expect(cards[2].hasAttribute('data-done')).toBe(true);
    expect(cards[2].querySelector('.challenge__progress')?.textContent).toBe('Réussi');
    expect(element.querySelector('.challenges__left')?.textContent).toBe('Encore 2 jours');
    expect(element.querySelector('.challenges__last')?.textContent).toContain('1 défi sur 3');
  });

  it('signale les défis oral et écrit indisponibles sans IA', async () => {
    await render(DASHBOARD, { ...CHALLENGES, challenges: CHALLENGES.challenges.map((c) => ({ ...c, available: c.kind === 'regularity' })) });

    expect(element.querySelectorAll('.challenge__off').length).toBe(2);
  });

  it('liste mes pièges, les plus fréquents d’abord, et retire celui que j’ai compris', async () => {
    await render();

    const traps = Array.from(element.querySelectorAll('.trap'));
    expect(traps.map((t) => t.querySelector('.trap__wrong')?.textContent)).toEqual(['I am agree', 'actually']);
    expect(traps[0].querySelector('.trap__right')?.textContent).toBe('I agree');
    expect(traps[0].querySelector('.trap__count')?.textContent).toBe('×3');
    expect(traps[0].querySelector('.trap__why')?.textContent).toContain('Grammaire');
    expect(element.querySelector('.more')?.textContent).toContain('1 autre piège');

    traps[1].querySelector<HTMLButtonElement>('.trap__done')!.click();
    const request = http.expectOne('/api/mistakes/m2');
    expect(request.request.method).toBe('DELETE');
    request.flush({ success: true, error_code: null, error: null, message: null, data: null });
    await fixture.whenStable();
    expect(element.querySelectorAll('.trap').length).toBe(1);
  });

  it('explique d’où viendront les pièges quand il n’y en a pas', async () => {
    await render(DASHBOARD, CHALLENGES, { total: 0, mistakes: [] });

    expect(element.querySelector('app-learner-mistakes .empty')?.textContent).toContain('rédactions et tes conversations');
  });

  it('affiche une erreur et réessaie', async () => {
    http.expectOne((r) => r.url === '/api/progress/dashboard').error(new ProgressEvent('error'), { status: 0 });
    await fixture.whenStable();
    expect(element.querySelector('app-error-state')).not.toBeNull();

    element.querySelector<HTMLButtonElement>('app-error-state button')!.click();
    await fixture.whenStable();
    await render();
    expect(element.querySelector('app-error-state')).toBeNull();
  });
});

describe('progression : calculs d’affichage', () => {
  it('n’affiche pas d’évolution quand la période d’avant est vide', () => {
    const stats = buildStats({ ...DASHBOARD, previous: EMPTY_PERIOD });
    expect(stats.every((s) => s.delta === null)).toBe(true);
  });

  it('montre une baisse en neutre', () => {
    const stats = buildStats({ ...DASHBOARD, current: { ...DASHBOARD.current, cards_reviewed: 400 } });
    expect(stats[0].delta).toBe('−19 %');
    expect(stats[0].deltaTone).toBe('neutral');
  });

  it('arrondit le haut de l’axe', () => {
    expect(niceMax(days(3, '2026-12-01', [0, 0, 0]))).toBe(10);
    expect(niceMax(days(3, '2026-12-01', [7, 13, 2]))).toBe(20);
    expect(niceMax(days(3, '2026-12-01', [130]))).toBe(200);
  });

  it('ajoute Progression au menu', () => {
    expect(LEARNER_NAV.map((item) => item.link)).toContain('/progression');
  });
});
