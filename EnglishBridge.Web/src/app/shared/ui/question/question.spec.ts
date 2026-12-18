import { Component, NgModule, signal } from '@angular/core';
import { QuestionDto, QuestionResult } from '../../../core/api/test-models';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

const base: QuestionDto = {
  index: 0,
  format: 'typed',
  source: 'item_produce',
  prompt: 'tante',
  hint: null,
  options: [],
  exercise_type: null,
  direction: null,
};

@Component({
  standalone: false,
  template: `<app-question [question]="question()" [answer]="answer()" [result]="result()" (submitted)="sent.push($event)" />`,
})
class Host {
  readonly question = signal<QuestionDto>(base);
  readonly answer = signal<string | null>(null);
  readonly result = signal<QuestionResult | null>(null);
  readonly sent: string[] = [];
}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

async function setup(question: QuestionDto, answer: string | null = null) {
  const rendered = await renderHost(Host, HostModule);
  rendered.component.question.set(question);
  rendered.component.answer.set(answer);
  await rendered.fixture.whenStable();
  const submit = () => rendered.el.querySelector<HTMLButtonElement>('.question__submit')!;
  return { ...rendered, submit };
}

describe('Question', () => {
  it('envoie la réponse tapée, en anglais pour « comment dit-on »', async () => {
    const { el, fixture, component, submit } = await setup(base);
    expect(el.querySelector('.question__instruction')?.textContent).toContain('Comment dit-on en anglais');
    expect(el.querySelector('.question__prompt')?.getAttribute('lang')).toBe('fr');
    expect(submit().disabled).toBe(true);

    const input = el.querySelector('input')!;
    expect(input.getAttribute('lang')).toBe('en');
    input.value = '  Aunt ';
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    submit().click();
    expect(component.sent).toEqual(['Aunt']);
  });

  it('choisit une réponse au clic ou au clavier, puis montre la correction', async () => {
    const choice: QuestionDto = { ...base, format: 'choice', source: 'item_meaning', prompt: 'aunt', options: ['oncle', 'tante', 'cousin'] };
    const { el, fixture, component, submit } = await setup(choice);
    expect(el.querySelector('.question__prompt')?.getAttribute('lang')).toBe('en');

    el.querySelector('.question')!.dispatchEvent(new KeyboardEvent('keydown', { key: '3', bubbles: true }));
    await fixture.whenStable();
    const options = () => [...el.querySelectorAll<HTMLButtonElement>('.question__option')];
    expect(options()[2].getAttribute('data-state')).toBe('selected');

    options()[0].click();
    await fixture.whenStable();
    submit().click();
    expect(component.sent).toEqual(['oncle']);

    component.result.set({ correct: false, expected: 'tante', explanation: 'aunt = sœur du père ou de la mère' });
    await fixture.whenStable();
    expect(options()[0].getAttribute('data-state')).toBe('wrong');
    expect(options()[1].getAttribute('data-state')).toBe('right');
    expect(options().every((o) => o.disabled)).toBe(true);
    expect(el.querySelector('.question__expected')?.textContent).toContain('tante');
    expect(el.querySelector('.question__explanation')?.textContent).toContain('sœur');
    expect(el.querySelector('.question__submit')).toBeNull();
  });

  it('remet les mots dans l’ordre et peut en retirer', async () => {
    const reorder: QuestionDto = {
      ...base,
      source: 'exercise',
      format: 'reorder',
      exercise_type: 'reorder',
      prompt: 'Je suis ici',
      options: ['here', 'I', 'am'],
    };
    const { el, fixture, component, submit } = await setup(reorder);
    const bank = () => [...el.querySelectorAll<HTMLButtonElement>('.question__bank .question__word')];
    for (const word of ['I', 'here', 'am']) {
      bank().find((b) => b.textContent?.trim() === word)!.click();
      await fixture.whenStable();
    }

    expect(bank().length).toBe(0);
    const line = () => [...el.querySelectorAll<HTMLButtonElement>('.question__line .question__word')];
    line()[1].click();
    await fixture.whenStable();
    bank()[0].click();
    await fixture.whenStable();
    submit().click();
    expect(component.sent).toEqual(['I am here']);
  });

  it('reprend une réponse enregistrée et marque le blanc d’une phrase à compléter', async () => {
    const fill: QuestionDto = { ...base, source: 'exercise', exercise_type: 'fill_blank', prompt: 'She ___ a teacher.' };
    const { el } = await setup(fill, 'is');
    expect(el.querySelector('.question__instruction')?.textContent).toContain('Complète');
    expect(el.querySelector('.question__blank')).not.toBeNull();
    expect(el.querySelector('input')!.value).toBe('is');
  });

  it('reprend une phrase remise dans l’ordre', async () => {

    const reorder: QuestionDto = { ...base, format: 'reorder', exercise_type: 'reorder', source: 'exercise', options: ['b', 'a'] };
    const again = await setup(reorder, 'a b');
    expect([...again.el.querySelectorAll('.question__line .question__word')].map((w) => w.textContent?.trim())).toEqual(['a', 'b']);
  });
});
