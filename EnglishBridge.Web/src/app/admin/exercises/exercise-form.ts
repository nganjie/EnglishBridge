import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, FormControl, Validators } from '@angular/forms';
import { catchError, combineLatest, distinctUntilChanged, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, FIELD_MESSAGES, errorMessage } from '../../core/api/api-error';
import {
  CEFR_LEVELS,
  CefrLevel,
  DomainTreeDto,
  EXERCISE_TYPE_LABELS,
  ExerciseDto,
  ItemDto,
  LessonDto,
  SaveExerciseRequest,
} from '../../core/api/content-models';
import { ExerciseType, QuestionDto, TranslationDirection } from '../../core/api/test-models';
import { AdminContentService } from '../services/admin-content-service';

/** Marque du blanc d'une phrase à compléter (comme côté API). */
const BLANK = '___';

/** Édition d'un exercice : champs adaptés au type, éléments et mini-cours liés, aperçu de la question. */
@Component({
  selector: 'app-exercise-form',
  standalone: false,
  templateUrl: './exercise-form.html',
  styleUrl: './exercise-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExerciseForm {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly content = inject(AdminContentService);
  private readonly destroyRef = inject(DestroyRef);

  readonly exercise = input<ExerciseDto | null>(null);
  readonly tree = input.required<DomainTreeDto[]>();
  readonly themeId = input.required<string>();
  readonly level = input<CefrLevel | null>(null);
  readonly saved = output<ExerciseDto>();
  readonly cancelled = output<void>();

  protected readonly levels = CEFR_LEVELS;
  protected readonly types = Object.entries(EXERCISE_TYPE_LABELS) as [ExerciseType, string][];
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly serverErrors = signal<Readonly<Record<string, string>>>({});

  protected readonly form = this.fb.group({
    theme_id: ['', Validators.required],
    level: ['a1' as CefrLevel, Validators.required],
    type: ['multiple_choice' as ExerciseType, Validators.required],
    direction: ['fr_to_en' as TranslationDirection],
    prompt: ['', [Validators.required, Validators.maxLength(500)]],
    prompt_translation: [''],
    choices: this.fb.array<FormControl<string>>([]),
    answers: this.fb.array<FormControl<string>>([]),
    /** QCM : réponses justes, cochées parmi les choix. */
    correct: [[] as string[]],
    explanation: [''],
    image_url: ['', Validators.maxLength(500)],
    image_credit: ['', Validators.maxLength(200)],
    item_ids: [[] as string[]],
    lesson_id: [''],
  });

  private readonly value = toSignal(this.form.valueChanges.pipe(startWith(null), map(() => this.form.getRawValue())), {
    initialValue: this.form.getRawValue(),
  });
  protected readonly type = computed(() => this.value().type);

  /** Éléments et mini-cours du thème et du niveau choisis, pour les liens. */
  private readonly scope = toSignal(
    combineLatest([
      this.form.controls.theme_id.valueChanges.pipe(startWith(this.form.controls.theme_id.value)),
      this.form.controls.level.valueChanges.pipe(startWith(this.form.controls.level.value)),
    ]).pipe(
      map(([themeId, level]) => ({ themeId, level })),
      distinctUntilChanged((a, b) => a.themeId === b.themeId && a.level === b.level),
      switchMap(({ themeId, level }) =>
        themeId
          ? combineLatest([
              this.content.listItems({ theme_id: themeId, level, offset: 0, limit: 200 }).pipe(map((page) => page.data)),
              this.content.listLessons(themeId, level),
            ]).pipe(catchError(() => of([[], []] as [ItemDto[], LessonDto[]])))
          : of([[], []] as [ItemDto[], LessonDto[]]),
      ),
    ),
    { initialValue: [[], []] as [ItemDto[], LessonDto[]] },
  );
  protected readonly items = computed(() => this.scope()[0]);
  protected readonly lessons = computed(() => this.scope()[1]);

  /** La question telle que l'apprenant la verra. */
  protected readonly preview = computed<QuestionDto>(() => {
    const v = this.value();
    const choice = v.type === 'multiple_choice';
    const words = v.type === 'reorder' ? (v.answers[0] ?? '').split(/\s+/).filter(Boolean).reverse() : [];
    return {
      index: 0,
      format: choice ? 'choice' : v.type === 'reorder' ? 'reorder' : 'typed',
      source: 'exercise',
      prompt: v.prompt || 'Énoncé',
      hint: v.prompt_translation || null,
      options: choice ? v.choices.filter(Boolean) : words,
      exercise_type: v.type,
      direction: v.type === 'translation' ? v.direction : null,
    };
  });

  constructor() {
    effect(() => this.reset(this.exercise(), this.themeId(), this.level()));
  }

  protected list(kind: 'choices' | 'answers'): FormArray<FormControl<string>> {
    return this.form.controls[kind];
  }

  protected add(kind: 'choices' | 'answers', value = ''): void {
    this.list(kind).push(this.fb.control(value));
  }

  protected remove(kind: 'choices' | 'answers', index: number): void {
    const removed = this.list(kind).at(index).value;
    this.list(kind).removeAt(index);
    if (kind === 'choices') {
      this.form.controls.correct.setValue(this.form.controls.correct.value.filter((c) => c !== removed));
    }
  }

  protected isCorrect(choice: string): boolean {
    return !!choice && this.value().correct.includes(choice);
  }

  protected toggleCorrect(choice: string): void {
    const current = this.form.controls.correct.value;
    this.form.controls.correct.setValue(current.includes(choice) ? current.filter((c) => c !== choice) : [...current, choice]);
  }

  protected isLinked(itemId: string): boolean {
    return this.value().item_ids.includes(itemId);
  }

  protected toggleItem(itemId: string): void {
    const current = this.form.controls.item_ids.value;
    this.form.controls.item_ids.setValue(current.includes(itemId) ? current.filter((i) => i !== itemId) : [...current, itemId]);
  }

  protected insertBlank(): void {
    const prompt = this.form.controls.prompt;
    if (!prompt.value.includes(BLANK)) {
      prompt.setValue(`${prompt.value}${prompt.value && !prompt.value.endsWith(' ') ? ' ' : ''}${BLANK}`);
    }
  }

  protected fieldError(path: string, invalid = false): string | null {
    const server = this.serverErrors()[path];
    if (server) {
      return FIELD_MESSAGES[server] ?? FIELD_MESSAGES['invalid']!;
    }

    return invalid ? FIELD_MESSAGES['required']! : null;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const v = this.form.getRawValue();
    const choice = v.type === 'multiple_choice';
    const choices = choice ? v.choices.map((c) => c.trim()).filter(Boolean) : [];
    const request: SaveExerciseRequest = {
      theme_id: v.theme_id,
      level: v.level,
      type: v.type,
      direction: v.type === 'translation' ? v.direction : null,
      prompt: v.prompt.trim(),
      prompt_translation: v.prompt_translation.trim() || null,
      choices,
      answers: choice ? v.correct.filter((c) => choices.includes(c)) : v.answers.map((a) => a.trim()).filter(Boolean),
      explanation: v.explanation.trim() || null,
      item_ids: v.item_ids.filter((id) => this.items().some((i) => i.id === id)),
      lesson_id: v.lesson_id || null,
      image_url: v.image_url.trim() || null,
      image_credit: v.image_url.trim() ? v.image_credit.trim() || null : null,
      version: this.exercise()?.version,
    };

    const current = this.exercise();
    this.saving.set(true);
    this.error.set(null);
    this.serverErrors.set({});
    const save = current ? this.content.updateExercise(current.id, request) : this.content.createExercise(request);
    save.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (exercise) => {
        this.saving.set(false);
        this.saved.emit(exercise);
      },
      error: (e: unknown) => {
        this.saving.set(false);
        const error = ApiError.from(e);
        this.error.set(errorMessage(error.code));
        this.serverErrors.set(error.details);
      },
    });
  }

  private reset(exercise: ExerciseDto | null, themeId: string, level: CefrLevel | null): void {
    this.list('choices').clear();
    this.list('answers').clear();
    const type = exercise?.type ?? 'multiple_choice';
    this.form.reset({
      theme_id: exercise?.theme_id ?? themeId,
      level: exercise?.level ?? level ?? 'a1',
      type,
      direction: exercise?.direction ?? 'fr_to_en',
      prompt: exercise?.prompt ?? '',
      prompt_translation: exercise?.prompt_translation ?? '',
      correct: type === 'multiple_choice' ? (exercise?.answers ?? []) : [],
      explanation: exercise?.explanation ?? '',
      item_ids: exercise?.item_ids ?? [],
      lesson_id: exercise?.lesson_id ?? '',
      image_url: exercise?.image_url ?? '',
      image_credit: exercise?.image_credit ?? '',
    });
    for (const c of exercise?.choices.length ? exercise.choices : ['', '', '']) {
      this.add('choices', c);
    }

    for (const a of type !== 'multiple_choice' && exercise?.answers.length ? exercise.answers : ['']) {
      this.add('answers', a);
    }

    this.error.set(null);
    this.serverErrors.set({});
  }
}
