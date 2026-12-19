import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CefrLevel } from '../../core/api/content-models';
import { ImmersionApi } from '../../core/api/immersion-api';
import { RESOURCE_KIND_ICONS, RESOURCE_KIND_LABELS, RESOURCE_KIND_TONES, ResourceSummaryDto } from '../../core/api/immersion-models';

type ResourcesState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; resources: ResourceSummaryDto[] };

/** Page « Immersion » (spec immersion, IM3) : vidéos, podcasts, articles et textes par niveau, puis les mots gardés. */
@Component({
  selector: 'app-immersion-page',
  standalone: false,
  templateUrl: './immersion-page.html',
  styleUrl: './immersion-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImmersionPage {
  private readonly api = inject(ImmersionApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly levels = CEFR_LEVELS;
  protected readonly kinds = RESOURCE_KIND_LABELS;
  protected readonly icons = RESOURCE_KIND_ICONS;
  protected readonly tones = RESOURCE_KIND_TONES;
  protected readonly level = signal<CefrLevel | null>(null);
  protected readonly state = signal<ResourcesState>({ status: 'loading' });

  constructor() {
    this.load();
  }

  protected setLevel(level: CefrLevel | null): void {
    this.level.set(level);
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    this.api
      .resources(this.level())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resources) => this.state.set({ status: 'ready', resources }),
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }
}
