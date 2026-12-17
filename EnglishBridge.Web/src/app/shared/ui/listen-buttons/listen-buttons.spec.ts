import { Component, NgModule, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SPEECH_PLATFORM } from '../../../core/audio/speech-platform';
import { SLOW_RATE } from '../../../core/audio/speech-service';
import { FakeSpeechPlatform } from '../../../core/audio/speech-testing';
import { SharedModule } from '../../shared-module';

@Component({
  standalone: false,
  template: `<app-listen-buttons [text]="text()" [humanAudioUrl]="url()" />`,
})
class Host {
  readonly text = signal('mother');
  readonly url = signal<string | null>(null);
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('ListenButtons', () => {
  let platform: FakeSpeechPlatform;

  async function render(voices?: Partial<SpeechSynthesisVoice>[]) {
    localStorage.clear();
    platform = new FakeSpeechPlatform(voices);
    TestBed.configureTestingModule({
      imports: [HostModule],
      providers: [{ provide: SPEECH_PLATFORM, useValue: platform }],
    });
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const buttons = () => fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>;
    return { fixture, buttons };
  }

  it('lit le texte à vitesse normale et ralentie', async () => {
    const { fixture, buttons } = await render();

    buttons()[0].click();
    expect(platform.spoken[0].rate).toBe(1);
    buttons()[1].click();
    await fixture.whenStable();

    expect(platform.spoken[1].rate).toBe(SLOW_RATE);
    expect(buttons()[1].getAttribute('aria-pressed')).toBe('true');
    expect(buttons()[1].getAttribute('aria-label')).toBe('Arrêter : mother');
    expect(buttons()[0].getAttribute('aria-pressed')).toBe('false');
  });

  it("s'arrête quand on reclique sur le bouton en lecture", async () => {
    const { fixture, buttons } = await render();

    buttons()[0].click();
    await fixture.whenStable();
    buttons()[0].click();
    await fixture.whenStable();

    expect(buttons()[0].getAttribute('aria-pressed')).toBe('false');
    expect(platform.spoken.length).toBe(1);
  });

  it("désactivé sans voix anglaise, sauf pour l'enregistrement", async () => {
    const { fixture, buttons } = await render([]);

    expect(buttons()[0].disabled).toBe(true);
    expect(buttons()[1].disabled).toBe(true);
    expect(fixture.nativeElement.querySelector('.listen').getAttribute('title')).toBe('Aucune voix anglaise sur cet appareil');

    fixture.componentInstance.url.set('https://upload.wikimedia.org/x/En-uk-mother.ogg');
    await fixture.whenStable();
    expect(buttons()[0].disabled).toBe(false);
    expect(buttons()[1].disabled).toBe(true);
  });
});
