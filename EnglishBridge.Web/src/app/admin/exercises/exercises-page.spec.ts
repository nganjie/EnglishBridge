import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DomainTreeDto, ExerciseDto } from '../../core/api/content-models';
import { AdminModule } from '../admin-module';
import { ExercisesPage } from './exercises-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const TREE = [
  { id: 'd1', name: 'Relations', is_active: true, version: 1, themes: [{ id: 't1', name: 'Famille', description: null, is_active: true, version: 1 }] },
] as unknown as DomainTreeDto[];

const EXERCISE: ExerciseDto = {
  id: 'e1',
  theme_id: 't1',
  level: 'a1',
  type: 'fill_blank',
  direction: null,
  prompt: 'She ___ my aunt.',
  prompt_translation: "C'est ma tante.",
  choices: [],
  answers: ['is'],
  explanation: 'To be à la 3e personne.',
  item_ids: [],
  lesson_id: null,
  status: 'pending_review',
  source: 'ai',
  version: 4,
  updated_at: '2026-12-18T00:00:00Z',
};

describe('ExercisesPage', () => {
  let fixture: ComponentFixture<ExercisesPage>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ExercisesPage);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/admin/domains').flush(ok(TREE));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/exercises' && r.params.get('theme_id') === 't1').flush(ok([EXERCISE]));
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  /** Répond aux lectures des éléments et mini-cours du thème, faites par le formulaire. */
  async function flushScope(): Promise<void> {
    await fixture.whenStable();
    for (const r of http.match((req) => req.url === '/api/admin/items')) {
      r.flush(ok({ meta: { offset: 0, limit: 200, total: 1 }, data: [{ id: 'i1', english: 'aunt' }] }));
    }

    for (const r of http.match((req) => req.url === '/api/admin/lessons')) {
      r.flush(ok([]));
    }

    await fixture.whenStable();
  }

  const button = (label: string) =>
    Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.trim().startsWith(label))!;

  it('liste les exercices et filtre par type', async () => {
    expect(element.querySelector('tbody td')?.textContent).toContain('She ___ my aunt.');
    expect(element.textContent).toContain('Phrase à compléter');

    const select = element.querySelector<HTMLSelectElement>('#exercises-type')!;
    select.value = 'reorder';
    select.dispatchEvent(new Event('change'));
    http.expectOne((r) => r.url === '/api/admin/exercises' && r.params.get('type') === 'reorder').flush(ok([]));
    await fixture.whenStable();
    expect(element.textContent).toContain('Aucun exercice pour ces filtres.');
  });

  it('crée un QCM : choix, bonne réponse cochée, élément lié, aperçu', async () => {
    button('Nouvel exercice').click();
    await flushScope();

    const prompt = element.querySelector<HTMLTextAreaElement>('#exercise-prompt')!;
    prompt.value = 'Your mother’s sister is your…';
    prompt.dispatchEvent(new Event('input'));
    const choices = element.querySelectorAll<HTMLInputElement>('.answers__row input:not([type="checkbox"])');
    ['aunt', 'uncle', 'niece'].forEach((value, i) => {
      choices[i]!.value = value;
      choices[i]!.dispatchEvent(new Event('input'));
    });
    await fixture.whenStable();
    element.querySelector<HTMLInputElement>('.answers__row input[type="checkbox"]')!.click();
    element.querySelector<HTMLInputElement>('.links__item input')!.click();
    await fixture.whenStable();

    expect(Array.from(element.querySelectorAll('.exercise-editor__preview .question__option')).map((o) => o.textContent?.replace(/\d/, '').trim())).toEqual([
      'aunt',
      'uncle',
      'niece',
    ]);

    button('Enregistrer').click();
    const request = http.expectOne((r) => r.url === '/api/admin/exercises' && r.method === 'POST');
    expect(request.request.body).toEqual(
      expect.objectContaining({
        theme_id: 't1',
        type: 'multiple_choice',
        prompt: 'Your mother’s sister is your…',
        choices: ['aunt', 'uncle', 'niece'],
        answers: ['aunt'],
        item_ids: ['i1'],
        lesson_id: null,
      }),
    );
    request.flush(ok({ ...EXERCISE, id: 'e2' }));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/exercises' && r.method === 'GET').flush(ok([EXERCISE]));
    await fixture.whenStable();
    expect(element.querySelector('app-exercise-form')).toBeNull();
  });

  it('modifie un exercice existant avec sa version', async () => {
    (element.querySelector<HTMLButtonElement>('[aria-label="Modifier"]'))!.click();
    await flushScope();
    expect(element.querySelector<HTMLTextAreaElement>('#exercise-prompt')!.value).toBe('She ___ my aunt.');
    expect(element.querySelector<HTMLInputElement>('.answers__row input')!.value).toBe('is');

    button('Enregistrer').click();
    const request = http.expectOne('/api/admin/exercises/e1');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(expect.objectContaining({ type: 'fill_blank', answers: ['is'], version: 4 }));
    request.flush(ok(EXERCISE));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/exercises').flush(ok([EXERCISE]));
  });
});
