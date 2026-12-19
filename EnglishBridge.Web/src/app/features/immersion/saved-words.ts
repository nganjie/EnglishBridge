import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { ImmersionApi } from '../../core/api/immersion-api';
import { SavedWordDto } from '../../core/api/immersion-models';

type WordsState = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; words: SavedWordDto[] };

/**
 * « Mes mots » (spec immersion, IM6) : les mots cliqués dans les ressources, avec leur phrase. Un mot sans élément
 * attend que l'IA l'ajoute ; il passe alors tout seul dans les révisions.
 */
@Component({
  selector: 'app-saved-words',
  standalone: false,
  templateUrl: './saved-words.html',
  styleUrl: './saved-words.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SavedWords {
  private readonly api = inject(ImmersionApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly state = signal<WordsState>({ status: 'loading' });
  protected readonly pending = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    this.api
      .words()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (words) => this.state.set({ status: 'ready', words }),
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  protected remove(word: SavedWordDto): void {
    this.pending.set(word.id);
    this.error.set(null);
    this.api.deleteWord(word.id).subscribe({
      next: () => this.drop(word.id),
      error: (e: unknown) => {
        const code = ApiError.from(e).code;
        if (code === 'immersion.word_not_found') {
          this.drop(word.id);
        } else {
          this.pending.set(null);
          this.error.set(errorMessage(code));
        }
      },
    });
  }

  private drop(id: string): void {
    this.pending.set(null);
    this.state.update((s) => (s.status === 'ready' ? { status: 'ready', words: s.words.filter((w) => w.id !== id) } : s));
  }
}
