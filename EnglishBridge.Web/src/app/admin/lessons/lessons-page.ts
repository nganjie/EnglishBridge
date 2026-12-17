import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CefrLevel, DomainTreeDto, LessonDto } from '../../core/api/content-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminContentService } from '../services/admin-content-service';

/** Mini-cours d'un thème : liste par niveau et éditeur avec aperçu. */
@Component({
  selector: 'app-lessons-page',
  standalone: false,
  templateUrl: './lessons-page.html',
  styleUrl: './lessons-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonsPage implements OnInit {
  private readonly content = inject(AdminContentService);
  private readonly confirmService = inject(ConfirmService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly levels = CEFR_LEVELS;
  protected readonly tree = signal<DomainTreeDto[]>([]);
  protected readonly themeId = signal<string | null>(null);
  protected readonly level = signal<CefrLevel | null>(null);
  protected readonly lessons = signal<LessonDto[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly editing = signal<LessonDto | 'new' | null>(null);

  protected readonly editedLesson = computed(() => {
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

  protected delete(lesson: LessonDto): void {
    this.confirmService
      .confirm({ title: 'Confirmer la suppression', message: `Supprimer « ${lesson.title} » ?`, confirmLabel: 'Supprimer' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.content.deleteLesson(lesson.id)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({ next: () => this.onSaved(), error: (e: unknown) => this.fail(e) });
  }

  private load(): void {
    const themeId = this.themeId();
    if (!themeId) {
      this.lessons.set([]);
      return;
    }

    this.content
      .listLessons(themeId, this.level())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (lessons) => {
          this.error.set(null);
          this.lessons.set(lessons);
        },
        error: (e: unknown) => this.fail(e),
      });
  }

  private fail(error: unknown): void {
    this.error.set(errorMessage(ApiError.from(error).code));
  }
}
