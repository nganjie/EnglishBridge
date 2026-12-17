import { domainVisual } from './domain-visual';

describe('domainVisual', () => {
  it("choisit l'icône d'après le nom et le ton d'après la position, de façon stable", () => {
    expect(domainVisual('Vie quotidienne et famille', 0)).toEqual({ icon: 'users', tone: 'violet' });
    expect(domainVisual('Voyage', 2)).toEqual({ icon: 'plane', tone: 'sky' });
    expect(domainVisual('Inclassable', 6)).toEqual({ icon: 'layers', tone: 'coral' });
  });
});
