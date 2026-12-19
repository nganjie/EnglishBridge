import { Component, computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { LayoutModule } from '../layout-module';
import { Shell } from './shell';
import { DARK_SCHEME_QUERY } from '../../core/theme/theme-service';
import { RoleName } from '../../core/auth/account-models';
import { AuthService } from '../../core/auth/auth-service';

@Component({ standalone: true, template: '' })
class Blank {}

describe('Shell', () => {
  async function render(url = '/', roles: RoleName[] = ['Learner', 'Admin']) {
    localStorage.clear();
    const profile = signal({ id: 'u', email: 'a@b.c', display_name: 'Alex Martin', starting_level: 'a1' as const, roles, must_change_password: false });
    const fakeAuth = { profile, isAdmin: computed(() => profile().roles.includes('Admin')) };
    TestBed.configureTestingModule({
      imports: [LayoutModule],
      providers: [
        provideRouter([{ path: '', component: Blank }, { path: 'admin', component: Blank }]),
        { provide: DARK_SCHEME_QUERY, useValue: null },
        { provide: AuthService, useValue: fakeAuth },
      ],
    });
    const fixture = TestBed.createComponent(Shell);
    await TestBed.inject(Router).navigateByUrl(url);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('affiche la navigation en menu latéral et en barre d’onglets, entrée active marquée', async () => {
    const el = await render('/');
    const sidebar = el.querySelector('app-nav[data-variant="sidebar"]')!;
    const tabs = el.querySelector('app-nav[data-variant="tabs"]')!;

    const labels = (nav: Element) => Array.from(nav.querySelectorAll('a')).map((a) => a.textContent?.trim());
    expect(labels(sidebar)).toEqual(['Parcours', 'Session', 'Réviser', 'Tests', 'Écrire', 'Parler', 'Immersion', 'Progression', 'Administration']);
    expect(labels(tabs)).toEqual(['Parcours', 'Session', 'Réviser', 'Progression', 'Profil', 'Administration']);
    for (const nav of [sidebar, tabs]) {
      const links = Array.from(nav.querySelectorAll('a'));
      expect(links[0].getAttribute('aria-current')).toBe('page');
      expect(links[1].getAttribute('aria-current')).toBeNull();
    }
  });

  it('cache l’administration à un apprenant et mène au profil par l’avatar', async () => {
    const el = await render('/', ['Learner']);
    expect(el.querySelector('app-nav[data-variant="sidebar"]')!.textContent).not.toContain('Administration');
    const me = el.querySelector<HTMLAnchorElement>('.shell__me')!;
    expect(me.getAttribute('href')).toBe('/profil');
    expect(me.textContent).toContain('Alex Martin');
  });

  it('propose un lien d’évitement vers le contenu', async () => {
    const el = await render();

    expect(el.querySelector('a[href="#contenu"]')).not.toBeNull();
    expect(el.querySelector('main#contenu')).not.toBeNull();
  });

  it('change le thème et l’accent depuis les réglages rapides', async () => {
    const el = await render();
    const prefs = el.querySelector('.shell__sidebar app-preferences')!;

    (prefs.querySelector('button[aria-label="Thème sombre"]') as HTMLButtonElement).click();
    (Array.from(prefs.querySelectorAll('button')).find((b) => b.textContent === 'US') as HTMLButtonElement).click();
    TestBed.tick();

    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(localStorage.getItem('eb.theme')).toBe('dark');
    expect(localStorage.getItem('eb.accent')).toBe('en-US');
    expect(prefs.querySelector('button[aria-label="Thème sombre"]')?.getAttribute('aria-pressed')).toBe('true');
  });

  it('en-tête mobile : un bouton fait passer au thème suivant', async () => {
    const el = await render();
    const cycle = el.querySelector('.shell__header .prefs__cycle') as HTMLButtonElement;

    expect(cycle.getAttribute('aria-label')).toBe('Passer au thème clair');
    cycle.click();
    TestBed.tick();

    expect(localStorage.getItem('eb.theme')).toBe('light');
    expect(cycle.getAttribute('aria-label')).toBe('Passer au thème sombre');
  });
});
