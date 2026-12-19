import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormArray, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { ApiError, FIELD_MESSAGES, errorMessage } from '../../core/api/api-error';
import {
  CEFR_LEVELS,
  CefrLevel,
  DomainTreeDto,
  ITEM_TYPE_LABELS,
  ItemDto,
  ItemType,
  SaveItemRequest,
} from '../../core/api/content-models';
import { AdminContentService } from '../services/admin-content-service';

type ExampleGroup = FormGroup<{
  english: import('@angular/forms').FormControl<string>;
  french: import('@angular/forms').FormControl<string>;
}>;

function atLeastOne(control: AbstractControl): ValidationErrors | null {
  return (control as FormArray).length > 0 ? null : { required: true };
}

/** Création ou modification d'un élément ; au moins un exemple. */
@Component({
  selector: 'app-item-form',
  standalone: false,
  templateUrl: './item-form.html',
  styleUrl: './item-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ItemForm {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly content = inject(AdminContentService);
  private readonly destroyRef = inject(DestroyRef);

  /** Élément à modifier ; absent pour une création. */
  readonly item = input<ItemDto | null>(null);
  readonly tree = input.required<DomainTreeDto[]>();
  readonly defaultThemeId = input<string | null>(null);
  readonly saved = output<ItemDto>();
  readonly cancelled = output<void>();
  readonly openExisting = output<ItemDto>();

  protected readonly levels = CEFR_LEVELS;
  protected readonly types = Object.entries(ITEM_TYPE_LABELS) as [ItemType, string][];
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly duplicate = signal<ItemDto | null>(null);
  protected readonly serverErrors = signal<Readonly<Record<string, string>>>({});

  protected readonly form = this.fb.group({
    theme_id: ['', Validators.required],
    level: ['a1' as CefrLevel, Validators.required],
    type: ['word' as ItemType, Validators.required],
    english: ['', [Validators.required, Validators.maxLength(500)]],
    french: ['', [Validators.required, Validators.maxLength(500)]],
    phonetic: [''],
    notes: [''],
    human_audio_url: ['', Validators.maxLength(500)],
    pronunciation_check_needed: [false],
    image_url: ['', Validators.maxLength(500)],
    image_credit: ['', Validators.maxLength(200)],
    examples: this.fb.array<ExampleGroup>([], atLeastOne),
  });

  constructor() {
    effect(() => this.reset(this.item(), this.defaultThemeId()));
  }

  protected get examples(): FormArray<ExampleGroup> {
    return this.form.controls.examples;
  }

  protected addExample(english = '', french = ''): void {
    this.examples.push(
      this.fb.group({
        english: [english, [Validators.required, Validators.maxLength(500)]],
        french: [french, [Validators.required, Validators.maxLength(500)]],
      }),
    );
  }

  protected removeExample(index: number): void {
    this.examples.removeAt(index);
  }

  /** Erreur d'un champ : d'abord celle du serveur, sinon celle du formulaire une fois le champ touché. */
  protected fieldError(path: string, control: AbstractControl): string | null {
    const server = this.serverErrors()[path];
    if (server) {
      return FIELD_MESSAGES[server] ?? FIELD_MESSAGES['invalid']!;
    }

    if (control.invalid && control.touched) {
      return control.hasError('maxlength') ? FIELD_MESSAGES['too_long']! : FIELD_MESSAGES['required']!;
    }

    return null;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const current = this.item();
    const request: SaveItemRequest = {
      ...value,
      phonetic: value.phonetic.trim() || null,
      notes: value.notes.trim() || null,
      human_audio_url: value.human_audio_url.trim() || null,
      image_url: value.image_url.trim() || null,
      image_credit: value.image_url.trim() ? value.image_credit.trim() || null : null,
      version: current?.version,
    };

    this.saving.set(true);
    this.error.set(null);
    this.duplicate.set(null);
    this.serverErrors.set({});
    const save = current ? this.content.updateItem(current.id, request) : this.content.createItem(request);
    save.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (item) => {
        this.saving.set(false);
        this.saved.emit(item);
      },
      error: (e: unknown) => {
        this.saving.set(false);
        const error = ApiError.from<ItemDto>(e);
        this.error.set(errorMessage(error.code));
        this.serverErrors.set(error.details);
        if (error.code === 'content.duplicate' && error.data) {
          this.duplicate.set(error.data);
        }
      },
    });
  }

  private reset(item: ItemDto | null, defaultThemeId: string | null): void {
    this.examples.clear();
    this.form.reset({
      theme_id: item?.theme_id ?? defaultThemeId ?? '',
      level: item?.level ?? 'a1',
      type: item?.type ?? 'word',
      english: item?.english ?? '',
      french: item?.french ?? '',
      phonetic: item?.phonetic ?? '',
      notes: item?.notes ?? '',
      human_audio_url: item?.human_audio_url ?? '',
      pronunciation_check_needed: item?.pronunciation_check_needed ?? false,
      image_url: item?.image_url ?? '',
      image_credit: item?.image_credit ?? '',
    });
    for (const example of item?.examples ?? [{ english: '', french: '' }]) {
      this.addExample(example.english, example.french);
    }

    this.error.set(null);
    this.duplicate.set(null);
    this.serverErrors.set({});
  }
}
