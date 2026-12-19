import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { PaginatedResponse, ReviewEntryDto } from '../../core/api/content-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminModule } from '../admin-module';
import { ReviewPage } from './review-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

function entry(id: string, kind: 'item' | 'lesson', text: string): ReviewEntryDto {
  return {
    kind,
    id,
    theme_id: 't1',
    theme_name: 'Famille',
    level: 'a1',
    type: kind === 'item' ? 'word' : null,
    text,
    translation: kind === 'item' ? 'traduction' : null,
    status: 'pending_review',
    source: 'ai',
    version: 7,
    created_at: '2026-12-17T10:00:00Z',
    updated_at: '2026-12-17T10:00:00Z',
    human_audio_url: null,
    pronunciation_check_needed: kind === 'item',
  };
}

function page(...data: ReviewEntryDto[]): PaginatedResponse<ReviewEntryDto> {
  return { meta: { offset: 0, limit: 50, total: data.length }, data };
}

describe('ReviewPage', () => {
  let fixture: ComponentFixture<ReviewPage>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ConfirmService, useValue: { confirm: () => of(true) } },
      ],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ReviewPage);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/admin/domains').flush(ok([]));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/review' && r.params.get('status') === 'pending_review')
      .flush(ok(page(entry('i1', 'item', 'mother'), entry('l1', 'lesson', 'Possessive adjectives'))));
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function button(label: string): HTMLButtonElement {
    return Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find(
      (b) => b.textContent?.trim() === label || b.getAttribute('aria-label') === label,
    )!;
  }

  it('affiche éléments et mini-cours en attente', () => {
    const rows = element.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
    expect(rows[0]!.textContent).toContain('mother');
    expect(rows[1]!.textContent).toContain('Mini-cours');
    expect(button('Valider la sélection').disabled).toBe(true);
  });

  it("propose l'écoute et signale la prononciation à vérifier, pour les éléments seulement", () => {
    const rows = element.querySelectorAll('tbody tr');
    expect(rows[0]!.querySelector('app-listen-buttons')).not.toBeNull();
    expect(rows[0]!.querySelector('[aria-label="Prononciation à vérifier"]')).not.toBeNull();
    expect(rows[1]!.querySelector('app-listen-buttons')).toBeNull();
  });

  it('montre une ressource d’immersion avec son lien, sans édition, et la valide avec les ressources', async () => {
    const resource: ReviewEntryDto = {
      ...entry('r1', 'lesson', 'Holiday plans'),
      kind: 'resource',
      translation: 'Deux amis parlent de leurs vacances.',
      link: 'https://www.bbc.co.uk/learningenglish/holiday',
    };
    element.querySelector<HTMLSelectElement>('#review-kind')!.value = 'resource';
    element.querySelector<HTMLSelectElement>('#review-kind')!.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/review' && r.params.get('kind') === 'resource').flush(ok(page(resource)));
    await fixture.whenStable();

    const row = element.querySelector('tbody tr')!;
    expect(row.textContent).toContain('Immersion');
    expect(row.querySelector<HTMLAnchorElement>('a[aria-label="Ouvrir la source"]')!.href).toBe(resource.link);
    expect(row.querySelector('[aria-label="Modifier"]')).toBeNull();

    button('Valider').click();
    const request = http.expectOne('/api/admin/review/validate');
    expect(request.request.body).toEqual({ items: [], lessons: [], exercises: [], resources: [{ id: 'r1', version: 7 }] });
    request.flush(ok({ succeeded: 1, failed: 0, results: [] }));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/review').flush(ok(page()));
    http.expectOne('/api/admin/review/count').flush(ok({ items: 0, lessons: 0, exercises: 0, resources: 0 }));
  });

  it('valide la sélection en envoyant identifiants et versions par nature', async () => {
    element.querySelector<HTMLInputElement>('thead input[type="checkbox"]')!.click();
    await fixture.whenStable();
    expect(element.textContent).toContain('2 sélectionnés');

    button('Valider la sélection').click();
    const request = http.expectOne('/api/admin/review/validate');
    expect(request.request.body).toEqual({ items: [{ id: 'i1', version: 7 }], lessons: [{ id: 'l1', version: 7 }], exercises: [], resources: [] });
    request.flush(ok({ succeeded: 2, failed: 0, results: [] }));
    await fixture.whenStable();

    http.expectOne((r) => r.url === '/api/admin/review').flush(ok(page()));
    http.expectOne('/api/admin/review/count').flush(ok({ items: 0, lessons: 0, exercises: 0 }));
    await fixture.whenStable();
    expect(element.textContent).toContain('Rien à valider.');
  });

  it('signale les lignes refusées par le serveur', async () => {
    button('Rejeter').click();
    http.expectOne('/api/admin/review/reject').flush(
      ok({ succeeded: 0, failed: 1, results: [{ kind: 'item', id: 'i1', success: false, error_code: 'content.concurrent_update' }] }),
    );
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/review').flush(ok(page(entry('i1', 'item', 'mother'))));
    http.expectOne('/api/admin/review/count').flush(ok({ items: 1, lessons: 0, exercises: 0 }));
    await fixture.whenStable();

    const report = element.querySelector('.report')!;
    expect(report.textContent).toContain('mother');
    expect(report.textContent).toContain('modifié entre-temps');
  });

  it('la vue « Rejetés » recharge la file et masque le rejet', async () => {
    button('Rejetés').click();
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/review' && r.params.get('status') === 'rejected').flush(ok(page()));
    await fixture.whenStable();

    expect(button('Rejeter la sélection')).toBeUndefined();
    expect(element.textContent).toContain('Aucun contenu rejeté.');
  });

  it('envoie le motif du rejet avec la sélection, puis le vide', async () => {
    const reason = element.querySelector<HTMLInputElement>('.selection-bar input')!;
    reason.value = '  Phonétique absente.  ';
    reason.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    button('Rejeter').click();

    const request = http.expectOne('/api/admin/review/reject');
    expect(request.request.body.reason).toBe('Phonétique absente.');
    request.flush(ok({ succeeded: 1, failed: 0, results: [] }));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/review').flush(ok(page()));
    http.expectOne('/api/admin/review/count').flush(ok({ items: 0, lessons: 0, exercises: 0 }));
    await fixture.whenStable();

    expect(element.querySelector<HTMLInputElement>('.selection-bar input')!.value).toBe('');
  });

  it('« Tout valider » valide tout ce qui répond aux filtres et annonce le nombre', async () => {
    button('Tout valider (2)').click();

    const request = http.expectOne((r) => r.url === '/api/admin/review/validate-all');
    expect(request.request.method).toBe('POST');
    expect(request.request.params.keys()).toEqual([]);
    request.flush(ok({ items: 1, lessons: 1, exercises: 0, resources: 0, total: 2 }));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/review').flush(ok(page()));
    http.expectOne('/api/admin/review/count').flush(ok({ items: 0, lessons: 0, exercises: 0 }));
    await fixture.whenStable();

    expect(element.querySelector('.alert[data-kind="success"]')!.textContent).toContain('2 contenus validés.');
    expect(button('Tout valider (0)')).toBeUndefined();
  });
});
