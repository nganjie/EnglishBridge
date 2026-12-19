import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CefrLevel, DomainTreeDto } from '../../core/api/content-models';
import { RESOURCE_KIND_LABELS } from '../../core/api/immersion-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminContentService } from '../services/admin-content-service';
import { AdminImmersionService, AdminResourceDto } from '../services/admin-immersion-service';

/** Ressources d'immersion d'un thème : liste par niveau, ajout, correction et retrait (spec sources-immersion-admin). */
@Component({
  selector: 'app-resources-page',
  standalone: false,
  templateUrl: './resources-page.html',
  styleUrl: './resources-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResourcesPage implements OnInit {
  private readonly content = inject(AdminContentService);
  private readonly immersion = inject(AdminImmersionService);
  private readonly confirmService = inject(ConfirmService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly levels = CEFR_LEVELS;
  protected readonly kindLabels = RESOURCE_KIND_LABELS;
  protected readonly tree = signal<DomainTreeDto[]>([]);
  protected readonly themeId = signal<string | null>(null);
  protected readonly level = signal<CefrLevel | null>(null);
  protected readonly resources = signal<AdminResourceDto[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly editing = signal<AdminResourceDto | 'new' | null>(null);

  protected readonly editedResource = computed(() => {
    const editing = this.editing();
    return editing === 'new' ? null : editing;
  });

  ngOnInit(): void {
    this.content
      .getTree()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tree) => {
          this.tree.set(tree);
          if (!this.themeId()) {
            this.selectTheme(tree.flatMap((d) => d.themes)[0]?.id ?? null);
          }
        },
        error: (e: unknown) => this.fail(e),
      });
  }

  protected selectTheme(themeId: string | null): void {
    this.themeId.set(themeId);
    this.editing.set(null);
    this.load();
  }

  protected selectLevel(value: string): void {
    this.level.set((value || null) as CefrLevel | null);
    this.load();
  }

  protected onSaved(): void {
    this.editing.set(null);
    this.load();
  }

  protected delete(resource: AdminResourceDto): void {
    this.confirmService
      .confirm({ title: 'Confirmer la suppression', message: `Retirer « ${resource.title} » ?`, confirmLabel: 'Supprimer' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.immersion.delete(resource.id)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({ next: () => this.onSaved(), error: (e: unknown) => this.fail(e) });
  }

  private load(): void {
    const themeId = this.themeId();
    if (!themeId) {
      this.resources.set([]);
      return;
    }

    this.immersion
      .list(themeId, this.level())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resources) => {
          this.error.set(null);
          this.resources.set(resources);
        },
        error: (e: unknown) => this.fail(e),
      });
  }

  private fail(error: unknown): void {
    this.error.set(errorMessage(ApiError.from(error).code));
  }
}
