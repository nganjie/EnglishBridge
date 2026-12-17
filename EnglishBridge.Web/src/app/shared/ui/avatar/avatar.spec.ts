import { Component, NgModule, signal } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

@Component({ standalone: false, template: `<app-avatar [name]="name()" />` })
class Host {
  readonly name = signal('alex  nganjie martin');
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('Avatar', () => {
  it('affiche deux initiales et nomme la personne', async () => {
    const { fixture, el } = await renderHost(Host, HostModule);
    const avatar = el.querySelector('app-avatar')!;

    expect(avatar.textContent?.trim()).toBe('AN');
    expect(avatar.getAttribute('role')).toBe('img');
    expect(avatar.getAttribute('aria-label')).toBe('alex  nganjie martin');

    fixture.componentInstance.name.set('Léa');
    await fixture.whenStable();
    expect(avatar.textContent?.trim()).toBe('L');
  });
});
