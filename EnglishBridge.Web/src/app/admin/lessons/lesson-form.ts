import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, FormControl, FormGroup, Validators } from '@angular/forms';
import { map, startWith } from 'rxjs';
import { ApiError, FIELD_MESSAGES, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CefrLevel, DomainTreeDto, LessonDto, SaveLessonRequest } from '../../core/api/content-models';
import { LessonPreviewModel } from '../../shared/ui/lesson-preview/lesson-preview';
import { AdminContentService } from '../services/admin-content-service';

type PairGroup = FormGroup<{ english: FormControl<string>; french: FormControl<string> }>;

/** Édition d'un mini-cours avec son aperçu tel que l'apprenant le verra. */
@Component({
  selector: 'app-lesson-form',
  standalone: false,
  templateUrl: './lesson-form.html',
  styleUrl: './lesson-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonForm {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly content = inject(AdminContentService);
  private readonly destroyRef = inject(DestroyRef);

  readonly lesson = input<LessonDto | null>(null);
  readonly tree = input.required<DomainTreeDto[]>();
  readonly themeId = input.required<string>();
  readonly level = input<CefrLevel | null>(null);
  readonly saved = output<LessonDto>();
  readonly cancelled = output<void>();

  protected readonly levels = CEFR_LEVELS;
  protected readonly view = signal<'form' | 'preview'>('form');
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly serverErrors = signal<Readonly<Record<string, string>>>({});

  protected readonly form = this.fb.group({
    theme_id: ['', Validators.required],
    level: ['a1' as CefrLevel, Validators.required],
    title: ['', [Validators.required, Validators.maxLength(200)]],
    summary_en: ['', Validators.required],
    summary_fr: ['', Validators.required],
    explanation_en: ['', Validators.required],
    explanation_fr: ['', Validators.required],
    image_url: ['', Validators.maxLength(500)],
    image_credit: ['', Validators.maxLength(200)],
    examples: this.fb.array<PairGroup>([]),
    pitfalls: this.fb.array<PairGroup>([]),
  });

  protected readonly preview = toSignal(
    this.form.valueChanges.pipe(
      startWith(null),
      map((): LessonPreviewModel => this.form.getRawValue()),
    ),
    { initialValue: this.form.getRawValue() },
  );

  constructor() {
    effect(() => this.reset(this.lesson(), this.themeId(), this.level()));
  }

  protected pairs(kind: 'examples' | 'pitfalls'): FormArray<PairGroup> {
    return this.form.controls[kind];
  }

  protected addPair(kind: 'examples' | 'pitfalls', english = '', french = ''): void {
    this.pairs(kind).push(
      this.fb.group({ english: [english, Validators.required], french: [french, Validators.required] }),
    );
  }

  protected removePair(kind: 'examples' | 'pitfalls', index: number): void {
    this.pairs(kind).removeAt(index);
  }

  protected fieldError(path: string, invalid: boolean): string | null {
    const server = this.serverErrors()[path];
    if (server) {
      return FIELD_MESSAGES[server] ?? FIELD_MESSAGES['invalid']!;
    }

    return invalid ? FIELD_MESSAGES['required']! : null;
  }

  protected submit(): void {
    if (this.form.invalid || this.pairs('examples').length === 0) {
      this.form.markAllAsTouched();
      this.serverErrors.set(this.pairs('examples').length === 0 ? { examples: 'required' } : {});
      this.view.set('form');
      return;
    }

    const current = this.lesson();
    const value = this.form.getRawValue();
    const imageUrl = value.image_url.trim() || null;
    const request: SaveLessonRequest = {
      ...value,
      image_url: imageUrl,
      image_credit: imageUrl ? value.image_credit.trim() || null : null,
      version: current?.version,
    };
    this.saving.set(true);
    this.error.set(null);
    this.serverErrors.set({});
    const save = current ? this.content.updateLesson(current.id, request) : this.content.createLesson(request);
    save.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (lesson) => {
        this.saving.set(false);
        this.saved.emit(lesson);
      },
      error: (e: unknown) => {
        this.saving.set(false);
        const error = ApiError.from(e);
        this.error.set(errorMessage(error.code));
        this.serverErrors.set(error.details);
        this.view.set('form');
      },
    });
  }

  private reset(lesson: LessonDto | null, themeId: string, level: CefrLevel | null): void {
    this.pairs('examples').clear();
    this.pairs('pitfalls').clear();
    this.form.reset({
      theme_id: lesson?.theme_id ?? themeId,
      level: lesson?.level ?? level ?? 'a1',
      title: lesson?.title ?? '',
      summary_en: lesson?.summary_en ?? '',
      summary_fr: lesson?.summary_fr ?? '',
      explanation_en: lesson?.explanation_en ?? '',
      explanation_fr: lesson?.explanation_fr ?? '',
      image_url: lesson?.image_url ?? '',
      image_credit: lesson?.image_credit ?? '',
    });
    for (const pair of lesson?.examples ?? [{ english: '', french: '' }]) {
      this.addPair('examples', pair.english, pair.french);
    }

    for (const pair of lesson?.pitfalls ?? []) {
      this.addPair('pitfalls', pair.english, pair.french);
    }

    this.error.set(null);
    this.serverErrors.set({});
  }
}
