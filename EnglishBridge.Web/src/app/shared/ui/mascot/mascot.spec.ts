import { Component, NgModule, signal } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';
import { MascotMood } from './mascot';

@Component({ standalone: false, template: `<app-mascot [size]="64" [mood]="mood()" />` })
class Host {
  readonly mood = signal<MascotMood>('happy');
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('Mascot', () => {
  it('est décorative et change de visage selon son humeur', async () => {
    const { fixture, el } = await renderHost(Host, HostModule);
    const mascot = el.querySelector('app-mascot') as HTMLElement;

    expect(mascot.getAttribute('aria-hidden')).toBe('true');
    expect(mascot.style.getPropertyValue('--size')).toBe('64px');
    expect(mascot.querySelector('.mascot__star')).toBeNull();

    fixture.componentInstance.mood.set('cheer');
    await fixture.whenStable();
    expect(mascot.querySelectorAll('.mascot__star').length).toBe(3);

    fixture.componentInstance.mood.set('think');
    await fixture.whenStable();
    expect(mascot.querySelector('.mascot__question')?.textContent).toBe('?');
    expect(mascot.querySelector('.mascot__dot')).toBeNull();

    fixture.componentInstance.mood.set('sad');
    await fixture.whenStable();
    expect(mascot.querySelector('.mascot__tear')).not.toBeNull();
  });
});
