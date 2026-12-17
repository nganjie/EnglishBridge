import { Component, NgModule } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

@Component({ standalone: false, template: `<app-error-state message="Serveur indisponible." (retry)="retries = retries + 1" />` })
class Host {
  retries = 0;
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('ErrorState', () => {
  it('annonce l’erreur et propose de réessayer', async () => {
    const { el, component } = await renderHost(Host, HostModule);
    const state = el.querySelector('app-error-state')!;

    expect(state.getAttribute('role')).toBe('alert');
    expect(state.textContent).toContain('Serveur indisponible.');

    (state.querySelector('button') as HTMLButtonElement).click();
    expect(component.retries).toBe(1);
  });
});
