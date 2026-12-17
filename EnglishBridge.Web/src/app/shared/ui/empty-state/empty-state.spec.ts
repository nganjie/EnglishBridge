import { Component, NgModule } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

@Component({
  standalone: false,
  template: `<app-empty-state heading="Tout est révisé" mood="cheer"><p>Reviens demain.</p><a href="/">Explorer</a></app-empty-state>`,
})
class Host {}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('EmptyState', () => {
  it('affiche la mascotte, le titre et projette le texte et l’action', async () => {
    const { el } = await renderHost(Host, HostModule);

    expect(el.querySelector('h2')?.textContent).toBe('Tout est révisé');
    expect(el.querySelector('app-mascot .mascot__star')).not.toBeNull();
    expect(el.querySelector('.empty__body p')?.textContent).toBe('Reviens demain.');
    expect(el.querySelector('.empty__body a')?.textContent).toBe('Explorer');
  });
});
