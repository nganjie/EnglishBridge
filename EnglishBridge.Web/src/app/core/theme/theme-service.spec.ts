import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { DARK_SCHEME_QUERY, ThemeService } from './theme-service';

/** Fausse requête média : on peut basculer le thème du système pendant le test. */
class FakeQuery {
  matches = false;
  private listeners: Array<(e: { matches: boolean }) => void> = [];
  addEventListener(_: string, l: (e: { matches: boolean }) => void) {
    this.listeners.push(l);
  }
  removeEventListener() {}
  set(matches: boolean) {
    this.matches = matches;
    this.listeners.forEach((l) => l({ matches }));
  }
}

describe('ThemeService', () => {
  let query: FakeQuery;

  function create() {
    TestBed.configureTestingModule({ providers: [{ provide: DARK_SCHEME_QUERY, useValue: query }] });
    const service = TestBed.inject(ThemeService);
    TestBed.tick();
    return service;
  }
  const html = () => TestBed.inject(DOCUMENT).documentElement;

  beforeEach(() => {
    localStorage.clear();
    query = new FakeQuery();
  });

  it('suit le système par défaut', () => {
    const service = create();

    expect(service.preference()).toBe('system');
    expect(html().getAttribute('data-theme')).toBe('light');
  });

  it('passe en sombre quand le système change, sans rechargement', () => {
    const service = create();

    query.set(true);
    TestBed.tick();

    expect(service.resolved()).toBe('dark');
    expect(html().getAttribute('data-theme')).toBe('dark');
  });

  it('mémorise un choix explicite et ignore alors le système', () => {
    const service = create();

    service.set('dark');
    query.set(false);
    TestBed.tick();

    expect(localStorage.getItem('eb.theme')).toBe('dark');
    expect(html().getAttribute('data-theme')).toBe('dark');
  });

  it('relit le choix mémorisé et ignore une valeur inconnue', () => {
    localStorage.setItem('eb.theme', 'light');
    expect(create().preference()).toBe('light');

    TestBed.resetTestingModule();
    localStorage.setItem('eb.theme', 'sepia');
    expect(create().preference()).toBe('system');
  });
});
