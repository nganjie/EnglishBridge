import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, input, output, signal, viewChild } from '@angular/core';
import { FormControl } from '@angular/forms';
import { QuestionDto, QuestionResult, answerLanguage, promptLanguage, questionInstruction } from '../../../core/api/test-models';

/** Marque du blanc dans l'énoncé d'une phrase à compléter. */
const BLANK = '___';

let nextId = 0;

/**
 * Une question de test, de mini-quiz ou d'exercice de mini-cours : consigne, énoncé, réponse
 * (choix, saisie ou mots à remettre dans l'ordre) puis, si `result` est fourni, la correction.
 * Le composant n'enregistre rien : il émet la réponse, la page décide quoi en faire.
 */
@Component({
  selector: 'app-question',
  standalone: false,
  templateUrl: './question.html',
  styleUrl: './question.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(keydown)': 'onKey($event)' },
})
export class Question {
  readonly question = input.required<QuestionDto>();
  /** Réponse déjà donnée (reprise d'un test). */
  readonly answer = input<string | null>(null);
  /** Correction : affichée sous la question, les contrôles sont alors figés. */
  readonly result = input<QuestionResult | null>(null);
  readonly busy = input(false);
  readonly submitLabel = input('Vérifier');
  /** Place le curseur dans le champ (désactivé quand plusieurs questions sont affichées). */
  readonly autofocus = input(true);
  readonly submitted = output<string>();

  /** Identifiant du champ, unique sur la page (plusieurs exercices d'un mini-cours). */
  protected readonly fieldId = `question-answer-${++nextId}`;
  protected readonly typed = new FormControl('', { nonNullable: true });
  protected readonly choice = signal<string | null>(null);
  /** Indices (dans `options`) des mots placés, dans l'ordre. */
  protected readonly placed = signal<number[]>([]);

  protected readonly instruction = computed(() => questionInstruction(this.question()));
  protected readonly promptLang = computed(() => promptLanguage(this.question()));
  protected readonly answerLang = computed(() => answerLanguage(this.question()));
  /** Énoncé découpé autour du blanc (phrase à compléter), sinon une seule partie. */
  protected readonly promptParts = computed(() => {
    const q = this.question();
    const at = q.exercise_type === 'fill_blank' ? q.prompt.indexOf(BLANK) : -1;
    return at < 0 ? null : { before: q.prompt.slice(0, at), after: q.prompt.slice(at + BLANK.length) };
  });
  protected readonly bank = computed(() => {
    const used = new Set(this.placed());
    return this.question().options.map((word, index) => ({ word, index })).filter((w) => !used.has(w.index));
  });
  protected readonly locked = computed(() => this.busy() || this.result() !== null);
  protected readonly ready = computed(() => this.current().length > 0);

  private readonly field = viewChild<ElementRef<HTMLInputElement>>('field');
  private readonly typedValue = signal('');

  constructor() {
    this.typed.valueChanges.subscribe((value) => this.typedValue.set(value));
    effect(() => this.restore(this.question(), this.answer()));
    effect(() => {
      if (this.locked()) {
        this.typed.disable({ emitEvent: false });
      } else {
        this.typed.enable({ emitEvent: false });
        if (this.autofocus()) {
          this.field()?.nativeElement.focus();
        }
      }
    });
  }

  /** Réponse courante, telle qu'elle sera envoyée. */
  protected current(): string {
    switch (this.question().format) {
      case 'choice':
        return this.choice() ?? '';
      case 'reorder':
        return this.placed()
          .map((i) => this.question().options[i])
          .join(' ');
      default:
        return this.typedValue().trim();
    }
  }

  protected pick(option: string): void {
    if (!this.locked()) {
      this.choice.set(option);
    }
  }

  protected place(index: number): void {
    if (!this.locked()) {
      this.placed.update((list) => [...list, index]);
    }
  }

  protected unplace(position: number): void {
    if (!this.locked()) {
      this.placed.update((list) => list.filter((_, i) => i !== position));
    }
  }

  protected submit(): void {
    if (!this.locked() && this.ready()) {
      this.submitted.emit(this.current());
    }
  }

  /** Modificateur d'un choix une fois corrigé : bonne réponse, ou réponse fausse choisie. */
  protected optionState(option: string): 'right' | 'wrong' | 'selected' | null {
    const result = this.result();
    const chosen = this.choice() === option;
    if (!result) {
      return chosen ? 'selected' : null;
    }

    if (same(option, result.expected)) {
      return 'right';
    }

    return chosen ? 'wrong' : null;
  }

  /** Touches 1 à 5 : choisir une réponse (hors champ de saisie). */
  protected onKey(event: KeyboardEvent): void {
    if (this.question().format !== 'choice' || this.locked() || event.target instanceof HTMLInputElement) {
      return;
    }

    const option = this.question().options[Number(event.key) - 1];
    if (option !== undefined) {
      event.preventDefault();
      this.choice.set(option);
    }
  }

  private restore(question: QuestionDto, answer: string | null): void {
    const given = answer ?? '';
    this.choice.set(question.format === 'choice' && given ? given : null);
    this.typed.setValue(question.format === 'typed' ? given : '');
    this.placed.set(question.format === 'reorder' ? positions(question.options, given) : []);
  }
}

function same(a: string, b: string): boolean {
  return a.trim().toLocaleLowerCase() === b.trim().toLocaleLowerCase();
}

/** Retrouve les mots d'une réponse enregistrée dans la banque, chacun une seule fois. */
function positions(options: string[], answer: string): number[] {
  const used = new Set<number>();
  const result: number[] = [];
  for (const word of answer.split(/\s+/).filter(Boolean)) {
    const index = options.findIndex((o, i) => !used.has(i) && o === word);
    if (index < 0) {
      return [];
    }

    used.add(index);
    result.push(index);
  }

  return result;
}
