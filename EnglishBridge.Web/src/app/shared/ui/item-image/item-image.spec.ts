import { Component, NgModule, signal } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';
import { ItemImageSize } from './item-image';

const URL = 'https://upload.wikimedia.org/wikipedia/commons/a/a1/Apple.jpg';

@Component({
  standalone: false,
  template: `<app-item-image [url]="url()" credit="Jane Doe, CC BY-SA 4.0" alt="apple" [size]="size()" />`,
})
class Host {
  readonly url = signal<string | null>(URL);
  readonly size = signal<ItemImageSize>('lg');
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('ItemImage', () => {
  it('affiche l’image chargée à la demande avec son crédit, ou rien sans adresse', async () => {
    const { fixture, el } = await renderHost(Host, HostModule);
    const host = el.querySelector<HTMLElement>('app-item-image')!;
    const img = host.querySelector('img')!;

    expect(img.getAttribute('src')).toBe(URL);
    expect(img.getAttribute('alt')).toBe('apple');
    expect(img.getAttribute('loading')).toBe('lazy');
    expect(host.querySelector('figcaption')?.textContent).toContain('Jane Doe, CC BY-SA 4.0');

    fixture.componentInstance.size.set('sm');
    await fixture.whenStable();
    expect(host.querySelector('figcaption')).toBeNull();
    expect(img.getAttribute('title')).toBe('Jane Doe, CC BY-SA 4.0');

    fixture.componentInstance.url.set(null);
    await fixture.whenStable();
    expect(host.hidden).toBe(true);
    expect(host.querySelector('img')).toBeNull();
  });

  it('disparaît quand l’image ne se charge pas', async () => {
    const { fixture, el } = await renderHost(Host, HostModule);
    const host = el.querySelector<HTMLElement>('app-item-image')!;
    host.querySelector('img')!.dispatchEvent(new Event('error'));
    await fixture.whenStable();
    expect(host.hidden).toBe(true);
  });
});
