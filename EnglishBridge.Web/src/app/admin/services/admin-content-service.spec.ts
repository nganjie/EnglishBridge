import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api-error';
import { AdminContentService } from './admin-content-service';

describe('AdminContentService', () => {
  let service: AdminContentService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection(), provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AdminContentService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('envoie les filtres en snake_case et omet les valeurs vides', async () => {
    const result = firstValueFrom(
      service.listItems({ theme_id: 't1', level: 'a1', type: null, status: 'pending_review', q: '', offset: 50, limit: 50 }),
    );

    const request = http.expectOne((r) => r.url === '/api/admin/items');
    expect(request.request.params.keys().sort()).toEqual(['level', 'limit', 'offset', 'status', 'theme_id']);
    expect(request.request.params.get('status')).toBe('pending_review');
    request.flush({ success: true, error_code: null, error: null, message: null, data: { meta: { offset: 50, limit: 50, total: 0 }, data: [] } });

    expect((await result).meta.offset).toBe(50);
  });

  it("transforme un refus en ApiError avec l'élément existant d'un doublon", async () => {
    const result = firstValueFrom(
      service.createItem({ theme_id: 't1', level: 'a1', type: 'word', english: 'mother', french: 'mère', phonetic: null, notes: null, examples: [], human_audio_url: null, pronunciation_check_needed: false }),
    );

    http.expectOne('/api/admin/items').flush(
      { success: false, error_code: 'content.duplicate', error: null, message: null, data: { id: 'existing', english: 'mother' } },
      { status: 409, statusText: 'Conflict' },
    );

    const error = await result.then(
      () => null,
      (e: unknown) => e,
    );
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError<{ id: string }>).code).toBe('content.duplicate');
    expect((error as ApiError<{ id: string }>).data?.id).toBe('existing');
  });

  it("passe dry_run à l'import", () => {
    service.importContent({ domains: [] }, true).subscribe();

    const request = http.expectOne((r) => r.url === '/api/admin/import');
    expect(request.request.params.get('dry_run')).toBe('true');
    request.flush({ success: true, error_code: null, error: null, message: null, data: null });
  });

  it("exporte le contenu par GET /api/admin/export", () => {
    let result: unknown;
    service.exportContent().subscribe((d) => (result = d));
    http.expectOne({ method: 'GET', url: '/api/admin/export' }).flush({ success: true, error_code: null, error: null, message: null, data: { domains: [] } });
    expect(result).toEqual({ domains: [] });
  });

  it('file de validation : filtres, compteur et décisions', async () => {
    service.listReview({ status: 'rejected', kind: 'lesson', theme_id: null, offset: 0, limit: 50 }).subscribe();
    const list = http.expectOne((r) => r.url === '/api/admin/review');
    expect(list.request.params.get('kind')).toBe('lesson');
    expect(list.request.params.has('theme_id')).toBe(false);
    list.flush({ success: true, error_code: null, error: null, message: null, data: { meta: { offset: 0, limit: 50, total: 0 }, data: [] } });

    const count = firstValueFrom(service.countReview());
    http.expectOne('/api/admin/review/count').flush({ success: true, error_code: null, error: null, message: null, data: { items: 2, lessons: 1, exercises: 3 } });
    expect(await count).toEqual({ items: 2, lessons: 1, exercises: 3 });

    service.reject({ items: [{ id: 'i1', version: 3 }], lessons: [], exercises: [], resources: [] }).subscribe();
    const reject = http.expectOne('/api/admin/review/reject');
    expect(reject.request.method).toBe('POST');
    expect(reject.request.body).toEqual({ items: [{ id: 'i1', version: 3 }], lessons: [], exercises: [], resources: [] });
    reject.flush({ success: true, error_code: null, error: null, message: null, data: { succeeded: 1, failed: 0, results: [] } });
  });
});
