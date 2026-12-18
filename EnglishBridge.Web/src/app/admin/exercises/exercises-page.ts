import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CefrLevel, ContentStatus, DomainTreeDto, EXERCISE_TYPE_LABELS, ExerciseDto } from '../../core/api/content-models';
import { ExerciseType } from '../../core/api/test-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminContentService } from '../services/admin-content-service';

/** Exercices d'un thème : filtres (niveau, type, statut) et éditeur avec aperçu. */
@Component({
  selector: 'app-exercises-page',
  standalone: false,
  templateUrl: './exercises-page.html',
  styleUrl: './exercises-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExercisesPage implements OnInit {
  private readonly content = inject(AdminContentService);
  private readonly confirmService = inject(ConfirmService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly levels = CEFR_LEVELS;
  protected readonly types = Object.entries(EXERCISE_TYPE_LABELS) as [ExerciseType, string][];
  protected readonly typeLabels = EXERCISE_TYPE_LABELS;
  protected readonly tree = signal<DomainTreeDto[]>([]);
  protected readonly themeId = signal<string | null>(null);
  protected readonly level = signal<CefrLevel | null>(null);
  protected readonly type = signal<ExerciseType | null>(null);
  protected readonly status = signal<ContentStatus | null>(null);
  protected readonly exercises = signal<ExerciseDto[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly editing = signal<ExerciseDto | 'new' | null>(null);

  protected readonly editedExercise = computed(() => {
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

  protected setFilter(name: 'level' | 'type' | 'status', value: string): void {
    const v = value || null;
    if (name === 'level') {
      this.level.set(v as CefrLevel | null);
    } else if (name === 'type') {
      this.type.set(v as ExerciseType | null);
    } else {
      this.status.set(v as ContentStatus | null);
    }

    this.load();
  }

  protected onSaved(): void {
    this.editing.set(null);
    this.load();
  }

  protected delete(exercise: ExerciseDto): void {
    this.confirmService
      .confirm({ title: 'Confirmer la suppression', message: `Supprimer « ${exercise.prompt} » ?`, confirmLabel: 'Supprimer' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.content.deleteExercise(exercise.id)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({ next: () => this.onSaved(), error: (e: unknown) => this.fail(e) });
  }

  private load(): void {
    const themeId = this.themeId();
    if (!themeId) {
      this.exercises.set([]);
      return;
    }

    this.content
      .listExercises({ theme_id: themeId, level: this.level(), type: this.type(), status: this.status() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (exercises) => {
          this.error.set(null);
          this.exercises.set(exercises);
        },
        error: (e: unknown) => this.fail(e),
      });
  }

  private fail(error: unknown): void {
    this.error.set(errorMessage(ApiError.from(error).code));
  }
}
