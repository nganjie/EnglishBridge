import { Component, NgModule, signal } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';
import { Tone } from '../tone';

@Component({ standalone: false, template: `<app-icon-tile icon="users" [tone]="tone()" size="lg" />` })
class Host {
  readonly tone = signal<Tone>('mint');
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('IconTile', () => {
  it("affiche l'icône nommée, décorative, avec le ton et la taille", async () => {
    const { fixture, el } = await renderHost(Host, HostModule);
    const tile = el.querySelector('app-icon-tile')!;

    expect(tile.getAttribute('data-tone')).toBe('mint');
    expect(tile.getAttribute('data-size')).toBe('lg');
    expect(tile.querySelector('svg')?.getAttribute('aria-hidden')).toBe('true');
    expect(tile.querySelectorAll('svg *').length).toBeGreaterThan(0);

    fixture.componentInstance.tone.set('coral');
    await fixture.whenStable();
    expect(tile.getAttribute('data-tone')).toBe('coral');
  });
});
