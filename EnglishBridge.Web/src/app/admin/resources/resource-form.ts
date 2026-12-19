import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, Validators } from '@angular/forms';
import { ApiError, FIELD_MESSAGES, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CefrLevel, DomainTreeDto } from '../../core/api/content-models';
import { RESOURCE_KIND_LABELS, ResourceKind } from '../../core/api/immersion-models';
import { AdminImmersionService, AdminResourceDto, SaveResourceRequest } from '../services/admin-immersion-service';

/** Ajout ou correction d'une ressource d'immersion par l'administrateur (validée d'office). */
@Component({
  selector: 'app-resource-form',
  standalone: false,
  templateUrl: './resource-form.html',
  styleUrl: './resource-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResourceForm {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly immersion = inject(AdminImmersionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly resource = input<AdminResourceDto | null>(null);
  readonly tree = input.required<DomainTreeDto[]>();
  readonly themeId = input.required<string>();
  readonly level = input<CefrLevel | null>(null);
  readonly saved = output<AdminResourceDto>();
  readonly cancelled = output<void>();

  protected readonly levels = CEFR_LEVELS;
  protected readonly kinds = Object.entries(RESOURCE_KIND_LABELS) as [ResourceKind, string][];
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly serverErrors = signal<Readonly<Record<string, string>>>({});

  protected readonly form = this.fb.group({
    theme_id: ['', Validators.required],
    level: ['a1' as CefrLevel, Validators.required],
    kind: ['video' as ResourceKind, Validators.required],
    title: ['', [Validators.required, Validators.maxLength(200)]],
    url: [''],
    source_name: [''],
    summary: ['', Validators.required],
    text: ['', Validators.maxLength(6000)],
    duration_minutes: [null as number | null, [Validators.min(1), Validators.max(600)]],
  });

  private readonly kind = toSignal(this.form.controls.kind.valueChanges, { initialValue: this.form.controls.kind.value });
  /** Une lecture se fait dans l'application : son texte est obligatoire, son lien facultatif. */
  protected readonly isReading = computed(() => this.kind() === 'reading');

  constructor() {
    effect(() => this.reset(this.resource(), this.themeId(), this.level()));
  }

  protected fieldError(path: string, invalid: boolean): string | null {
    const server = this.serverErrors()[path];
    if (server) {
      return FIELD_MESSAGES[server] ?? FIELD_MESSAGES['invalid']!;
    }

    return invalid ? FIELD_MESSAGES['required']! : null;
  }

  protected touchedInvalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected submit(): void {
    const value = this.form.getRawValue();
    const missing: Record<string, string> = {};
    if (value.kind === 'reading' && !value.text.trim()) {
      missing['text'] = 'required';
    }

    if (value.kind !== 'reading' && !value.url.trim()) {
      missing['url'] = 'required';
    }

    if (this.form.invalid || Object.keys(missing).length) {
      this.form.markAllAsTouched();
      this.serverErrors.set(missing);
      return;
    }

    const current = this.resource();
    const request: SaveResourceRequest = {
      ...value,
      url: value.url.trim() || null,
      source_name: value.source_name.trim() || null,
      text: value.text.trim() || null,
      duration_minutes: value.duration_minutes || null,
      version: current?.version,
    };
    this.saving.set(true);
    this.error.set(null);
    this.serverErrors.set({});
    const save = current ? this.immersion.update(current.id, request) : this.immersion.create(request);
    save.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (resource) => {
        this.saving.set(false);
        this.saved.emit(resource);
      },
      error: (e: unknown) => {
        this.saving.set(false);
        const error = ApiError.from(e);
        this.error.set(errorMessage(error.code));
        this.serverErrors.set(error.details);
      },
    });
  }

  private reset(resource: AdminResourceDto | null, themeId: string, level: CefrLevel | null): void {
    this.form.reset({
      theme_id: resource?.theme_id ?? themeId,
      level: resource?.level ?? level ?? 'a1',
      kind: resource?.kind ?? 'video',
      title: resource?.title ?? '',
      url: resource?.url ?? '',
      source_name: resource?.source_name ?? '',
      summary: resource?.summary ?? '',
      text: resource?.text ?? '',
      duration_minutes: resource?.duration_minutes ?? null,
    });
    this.error.set(null);
    this.serverErrors.set({});
  }
}
