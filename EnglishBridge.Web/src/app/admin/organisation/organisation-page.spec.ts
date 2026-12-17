import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DomainTreeDto } from '../../core/api/content-models';
import { AdminModule } from '../admin-module';
import { OrganisationPage } from './organisation-page';

function domain(id: string, name: string, position: number, themeNames: string[] = []): DomainTreeDto {
  return {
    id,
    name,
    position,
    is_active: true,
    version: 1,
    themes: themeNames.map((themeName, i) => ({
      id: `${id}-t${i}`,
      domain_id: id,
      name: themeName,
      description: null,
      position: i,
      is_active: true,
      version: 1,
      item_count: 0,
      lesson_count: 0,
    })),
  };
}

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

describe('OrganisationPage', () => {
  let fixture: ComponentFixture<OrganisationPage>;
  let http: HttpTestingController;
  let element: HTMLElement;

  const tree = [domain('d1', 'Fondamentaux', 0, ['Alphabet', 'Couleurs']), domain('d2', 'Vie quotidienne', 1)];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(OrganisationPage);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/admin/domains').flush(ok(tree));
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function buttons(label: string): HTMLButtonElement[] {
    return Array.from(element.querySelectorAll<HTMLButtonElement>(`button[aria-label="${label}"]`));
  }

  it('affiche les domaines et leurs thèmes dans l’ordre', () => {
    const domains = Array.from(element.querySelectorAll('h2.row__name')).map((h) => h.textContent?.trim());
    expect(domains).toEqual(['Fondamentaux', 'Vie quotidienne']);
    expect(element.textContent).toContain('Alphabet');
    expect(element.textContent).toContain('Couleurs');
  });

  it('descendre un domaine envoie le nouvel ordre puis recharge l’arborescence', async () => {
    buttons('Descendre')[0].click();

    const request = http.expectOne('/api/admin/domains/order');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ ids: ['d2', 'd1'] });
    request.flush(ok(null));

    http.expectOne('/api/admin/domains').flush(ok([domain('d2', 'Vie quotidienne', 0), domain('d1', 'Fondamentaux', 1)]));
    await fixture.whenStable();

    const domains = Array.from(element.querySelectorAll('h2.row__name')).map((h) => h.textContent?.trim());
    expect(domains).toEqual(['Vie quotidienne', 'Fondamentaux']);
  });

  it('monter un thème envoie l’ordre des thèmes du domaine', () => {
    // Boutons « Monter » : domaine d1, thèmes d1 (Alphabet, Couleurs), domaine d2.
    buttons('Monter')[2].click();

    const request = http.expectOne('/api/admin/domains/d1/themes/order');
    expect(request.request.body).toEqual({ ids: ['d1-t1', 'd1-t0'] });
    request.flush(ok(null));
    http.expectOne('/api/admin/domains').flush(ok(tree));
  });

  it('le premier élément ne peut pas monter, le dernier ne peut pas descendre', () => {
    expect(buttons('Monter')[0].disabled).toBe(true);
    expect(buttons('Descendre').at(-1)!.disabled).toBe(true);
  });

  it('affiche le message d’erreur renvoyé par l’API', async () => {
    buttons('Descendre')[0].click();
    http
      .expectOne('/api/admin/domains/order')
      .flush({ success: false, error_code: 'content.invalid_order', error: 'x', message: null, data: null }, { status: 400, statusText: 'Bad Request' });
    http.expectOne('/api/admin/domains').flush(ok(tree));
    await fixture.whenStable();

    expect(element.querySelector('.alert')).not.toBeNull();
  });
});
