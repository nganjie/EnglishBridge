import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AdminModule } from '../admin-module';
import { AdminResourceDto } from '../services/admin-immersion-service';
import { ResourcesPage } from './resources-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const tree = [{ id: 'd1', name: 'Vie quotidienne', position: 0, is_active: true, version: 1,
  themes: [{ id: 't1', domain_id: 'd1', name: 'Nourriture', description: null, position: 0, is_active: true, version: 1 }] }];

const resource: AdminResourceDto = {
  id: 'r1', theme_id: 't1', theme_name: 'Nourriture', level: 'a2', kind: 'video', title: 'Cooking pasta',
  url: 'https://www.youtube.com/watch?v=x', source_name: 'YouTube', summary: 'Une recette simple.', text: null,
  duration_minutes: 6, version: 3, status: 'pending_review', source: 'ai', updated_at: '2026-12-19T10:00:00Z',
};

describe('ResourcesPage', () => {
  let fixture: ComponentFixture<ResourcesPage>;
  let http: HttpTestingController;
  let el: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ResourcesPage);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/admin/domains').flush(ok(tree));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/immersion/resources' && r.params.get('theme_id') === 't1').flush(ok([resource]));
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function type(selector: string, value: string): void {
    const input = el.querySelector<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event(input instanceof HTMLSelectElement ? 'change' : 'input'));
  }

  it('liste les ressources du thème avec leur statut', () => {
    expect(el.querySelector('tbody td')?.textContent).toBe('Cooking pasta');
    expect(el.textContent).toContain('Vidéo');
  });

  it('ajoute une lecture : son texte est obligatoire, pas son lien', async () => {
    el.querySelector<HTMLButtonElement>('app-page-header .btn--primary')!.click();
    await fixture.whenStable();
    type('#resource-kind', 'reading');
    type('#resource-title', 'A day in London');
    type('#resource-summary', 'Une journée à Londres.');
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('form button[type=submit]')!.click();
    await fixture.whenStable();
    expect(el.querySelector('.field__error')?.textContent).toBe('Obligatoire');

    type('#resource-text', 'I woke up early and took the tube.');
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('form button[type=submit]')!.click();
    const request = http.expectOne({ method: 'POST', url: '/api/admin/immersion/resources' });
    expect(request.request.body).toEqual({
      theme_id: 't1', level: 'a1', kind: 'reading', title: 'A day in London', url: null, source_name: null,
      summary: 'Une journée à Londres.', text: 'I woke up early and took the tube.', duration_minutes: null, version: undefined,
    });
    request.flush(ok({ ...resource, id: 'r2', kind: 'reading', status: 'validated', source: 'manual' }));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/immersion/resources').flush(ok([resource]));
    await fixture.whenStable();
    expect(el.querySelector('form')).toBeNull();
  });

  it('corrige une ressource avec sa version', async () => {
    el.querySelector<HTMLButtonElement>('button[aria-label="Modifier"]')!.click();
    await fixture.whenStable();
    expect(el.querySelector<HTMLInputElement>('#resource-title')!.value).toBe('Cooking pasta');
    type('#resource-title', 'Cooking pasta at home');
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('form button[type=submit]')!.click();
    const request = http.expectOne({ method: 'PUT', url: '/api/admin/immersion/resources/r1' });
    expect(request.request.body).toMatchObject({ title: 'Cooking pasta at home', version: 3, kind: 'video' });
    request.flush(ok(resource));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/immersion/resources').flush(ok([resource]));
  });
});
