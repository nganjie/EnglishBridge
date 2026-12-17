import { Component, NgModule, signal } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

@Component({ standalone: false, template: `<app-progress-ring [value]="value()" label="Progression du thème" />` })
class Host {
  readonly value = signal(45.4);
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('ProgressRing', () => {
  it('expose une barre de progression accessible, arrondie et bornée', async () => {
    const { fixture, el } = await renderHost(Host, HostModule);
    const ring = el.querySelector('app-progress-ring')!;

    expect(ring.getAttribute('role')).toBe('progressbar');
    expect(ring.getAttribute('aria-label')).toBe('Progression du thème');
    expect(ring.getAttribute('aria-valuenow')).toBe('45');
    expect(ring.textContent).toContain('45');

    fixture.componentInstance.value.set(140);
    await fixture.whenStable();
    expect(ring.getAttribute('aria-valuenow')).toBe('100');
    expect(ring.querySelector('.ring__value')?.getAttribute('stroke-dasharray')).toBe('100 100');
  });
});
