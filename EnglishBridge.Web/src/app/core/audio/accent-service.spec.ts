import { TestBed } from '@angular/core/testing';
import { AccentService } from './accent-service';

describe('AccentService', () => {
  beforeEach(() => localStorage.clear());

  it('est britannique par défaut', () => {
    expect(TestBed.inject(AccentService).accent()).toBe('en-GB');
  });

  it("mémorise l'accent choisi", () => {
    TestBed.inject(AccentService).set('en-US');

    expect(localStorage.getItem('eb.accent')).toBe('en-US');
    TestBed.resetTestingModule();
    expect(TestBed.inject(AccentService).accent()).toBe('en-US');
  });

  it('ignore une valeur mémorisée inconnue', () => {
    localStorage.setItem('eb.accent', 'fr-FR');

    expect(TestBed.inject(AccentService).accent()).toBe('en-GB');
  });

  it("suit l'accent par défaut de la plateforme tant que l'apprenant n'a pas choisi", () => {
    TestBed.inject(AccentService).applyDefault('en-US');
    expect(TestBed.inject(AccentService).accent()).toBe('en-US');

    TestBed.resetTestingModule();
    localStorage.setItem('eb.accent', 'en-GB');
    const chosen = TestBed.inject(AccentService);
    chosen.applyDefault('en-US');
    expect(chosen.accent()).toBe('en-GB');
  });
});
