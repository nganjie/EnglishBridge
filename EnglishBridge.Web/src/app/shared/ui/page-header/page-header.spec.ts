import { Component, NgModule } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

@Component({
  standalone: false,
  template: `<app-page-header heading="Parcours" subtitle="Choisis un domaine."><button type="button">Filtrer</button></app-page-header>`,
})
class Host {}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('PageHeader', () => {
  it('affiche le titre de page, le sous-titre et les actions', async () => {
    const { el } = await renderHost(Host, HostModule);

    expect(el.querySelector('h1')?.textContent).toBe('Parcours');
    expect(el.querySelector('.header__subtitle')?.textContent).toBe('Choisis un domaine.');
    expect(el.querySelector('.header__actions button')?.textContent).toBe('Filtrer');
  });
});
