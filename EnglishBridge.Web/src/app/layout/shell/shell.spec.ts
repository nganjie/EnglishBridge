import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { LayoutModule } from '../layout-module';
import { Shell } from './shell';
import { DARK_SCHEME_QUERY } from '../../core/theme/theme-service';

@Component({ standalone: true, template: '' })
class Blank {}

describe('Shell', () => {
  async function render(url = '/') {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [LayoutModule],
      providers: [
        provideRouter([{ path: '', component: Blank }, { path: 'admin', component: Blank }]),
        { provide: DARK_SCHEME_QUERY, useValue: null },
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

    for (const nav of [sidebar, tabs]) {
      const links = Array.from(nav.querySelectorAll('a'));
      expect(links.map((a) => a.textContent?.trim())).toEqual(['Parcours', 'Administration']);
      expect(links[0].getAttribute('aria-current')).toBe('page');
      expect(links[1].getAttribute('aria-current')).toBeNull();
    }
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
