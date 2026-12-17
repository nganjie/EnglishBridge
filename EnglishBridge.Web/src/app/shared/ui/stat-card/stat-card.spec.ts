import { Component, NgModule, signal } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

@Component({
  standalone: false,
  template: `<app-stat-card [value]="14" label="cartes à réviser" icon="layers" tone="coral" [delta]="delta()" />`,
})
class Host {
  readonly delta = signal<string | null>(null);
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('StatCard', () => {
  it('affiche la valeur, le libellé et la variation seulement si elle existe', async () => {
    const { fixture, el } = await renderHost(Host, HostModule);

    expect(el.querySelector('.stat__value')?.textContent).toBe('14');
    expect(el.querySelector('.stat__label')?.textContent).toBe('cartes à réviser');
    expect(el.querySelector('app-icon-tile')?.getAttribute('data-tone')).toBe('coral');
    expect(el.querySelector('.stat__delta')).toBeNull();

    fixture.componentInstance.delta.set('+18 %');
    await fixture.whenStable();
    expect(el.querySelector('.stat__delta')?.textContent).toBe('+18 %');
  });
});
