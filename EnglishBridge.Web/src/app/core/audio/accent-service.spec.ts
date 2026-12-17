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
});
