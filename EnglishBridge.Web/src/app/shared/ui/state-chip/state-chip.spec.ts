import { Component, NgModule, signal } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';
import { LearningState } from './state-chip';

@Component({ standalone: false, template: `<app-state-chip [state]="state()" />` })
class Host {
  readonly state = signal<LearningState>('new');
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('StateChip', () => {
  it("porte toujours un texte en plus de la couleur", async () => {
    const { fixture, el } = await renderHost(Host, HostModule);
    const chip = el.querySelector('app-state-chip')!;
    const expected: Array<[LearningState, string, string]> = [
      ['new', 'Nouveau', 'neutral'],
      ['learning', 'En apprentissage', 'sun'],
      ['acquired', 'Acquis', 'mint'],
      ['mastered', 'Maîtrisé', 'violet'],
      ['to_review', 'À revoir', 'coral'],
    ];

    for (const [state, label, tone] of expected) {
      fixture.componentInstance.state.set(state);
      await fixture.whenStable();
      expect(chip.textContent?.trim()).toBe(label);
      expect(chip.getAttribute('data-tone')).toBe(tone);
    }
  });
});
