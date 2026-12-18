import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { StudyApi } from '../../core/api/study-api';
import { TestApi } from '../../core/api/test-api';
import { ReviewRating, StudySessionDto } from '../../core/api/study-models';

type StudyState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; session: StudySessionDto };

/** Session du jour : une étape à la fois, jusqu'à ce qu'il n'y ait plus rien à faire. */
@Component({
  selector: 'app-study-page',
  standalone: false,
  templateUrl: './study-page.html',
  styleUrl: './study-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudyPage {
  private readonly api = inject(StudyApi);
  private readonly tests = inject(TestApi);
  private readonly destroyRef = inject(DestroyRef);
  /** Début de l'étape affichée, pour la durée de réponse. */
  private stepStartedAt = performance.now();

  protected readonly state = signal<StudyState>({ status: 'loading' });
  protected readonly busy = signal(false);

  protected readonly session = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.session : null;
  });

  /** Avancement : réponses du jour sur réponses du jour + ce qui reste (un élément nouveau = trois cartes). */
  protected readonly progress = computed(() => {
    const counts = this.session()?.counts;
    if (!counts) {
      return 0;
    }

    const total = counts.reviewed + counts.due + counts.new_remaining * 3;
    return total === 0 ? 100 : Math.round((counts.reviewed / total) * 100);
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    this.run(this.api.session());
  }

  protected seen(itemId: string): void {
    this.run(this.api.seen(itemId));
  }

  protected lessonSeen(lessonId: string): void {
    this.run(this.api.lessonSeen(lessonId));
  }

  protected skipQuiz(): void {
    this.run(this.tests.skipQuiz());
  }

  protected quizDone(): void {
    this.run(this.api.session());
  }

  protected rate(rating: ReviewRating): void {
    const card = this.session()?.step.card;
    if (!card) {
      return;
    }

    this.run(this.api.answer(card.id, rating, card.reps, Math.round(performance.now() - this.stepStartedAt)));
  }

  private run(request: Observable<StudySessionDto>): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (session) => {
        this.busy.set(false);
        this.stepStartedAt = performance.now();
        this.state.set({ status: 'ready', session });
      },
      error: (e: unknown) => {
        this.busy.set(false);
        const error = ApiError.from(e);
        // Carte déjà notée ailleurs (double clic, autre onglet) : on reprend simplement l'étape suivante.
        if (error.code === 'study.card_not_due' || error.code === 'study.card_not_found') {
          this.run(this.api.session());
          return;
        }

        this.state.set({ status: 'error', message: errorMessage(error.code) });
      },
    });
  }
}
