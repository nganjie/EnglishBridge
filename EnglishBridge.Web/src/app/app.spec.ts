import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RouterModule } from '@angular/router';
import { App } from './app';
import { SharedModule } from './shared/shared-module';

describe('App', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [App],
      imports: [RouterModule.forRoot([]), SharedModule],
      providers: [provideZonelessChangeDetection(), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render() {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return fixture;
  }

  function statusText(element: HTMLElement): string {
    return element.querySelector('[role="status"]')?.textContent?.trim() ?? '';
  }

  it('affiche la vérification en cours avant la réponse', async () => {
    const fixture = await render();

    expect(statusText(fixture.nativeElement)).toContain('API : vérification');
    http.expectOne('/api/health');
  });

  it("affiche « disponible » quand l'API joint la base", async () => {
    const fixture = await render();

    http.expectOne('/api/health').flush({
      success: true,
      error_code: null,
      error: null,
      message: null,
      data: { status: 'healthy', database: true },
    });
    await fixture.whenStable();

    expect(statusText(fixture.nativeElement)).toContain('API : disponible');
  });

  it('affiche « indisponible » et permet de réessayer sur une erreur 503', async () => {
    const fixture = await render();

    http.expectOne('/api/health').flush(
      { success: false, error_code: 'health.database_unreachable', error: null, message: null, data: { status: 'unhealthy', database: false } },
      { status: 503, statusText: 'Service Unavailable' },
    );
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(statusText(element)).toContain('API : indisponible');

    element.querySelector<HTMLButtonElement>('button[aria-label="Réessayer"]')!.click();
    await fixture.whenStable();
    http.expectOne('/api/health');
  });
});
