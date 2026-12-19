import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { ImmersionApi } from '../../core/api/immersion-api';
import { RESOURCE_KIND_LABELS, ResourceDto, ResourceKind, SavedWordDto } from '../../core/api/immersion-models';
import { TextSentence, splitText, wordKey } from './reading-text';

type ResourceState = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; resource: ResourceDto };

interface Selection {
  word: string;
  sentence: string;
}

type SaveState = { status: 'idle' } | { status: 'saving' } | { status: 'saved'; word: SavedWordDto } | { status: 'error'; message: string };

const OPEN_LABELS: Record<ResourceKind, string> = {
  video: 'Regarder',
  podcast: 'Écouter',
  article: 'Lire l’article',
  reading: 'Ouvrir la source',
};

/**
 * Une ressource d'immersion (spec immersion, IM4) : le lien vers la source et, quand il y en a un, le texte dont
 * chaque mot se clique. Le mot choisi part dans « Mes mots » avec sa phrase, et dans les révisions s'il est au parcours.
 */
@Component({
  selector: 'app-resource-page',
  standalone: false,
  templateUrl: './resource-page.html',
  styleUrl: './resource-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResourcePage {
  private readonly api = inject(ImmersionApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';

  protected readonly kinds = RESOURCE_KIND_LABELS;
  protected readonly openLabels = OPEN_LABELS;
  protected readonly state = signal<ResourceState>({ status: 'loading' });
  protected readonly paragraphs = computed<TextSentence[][]>(() => {
    const s = this.state();
    return s.status === 'ready' && s.resource.text ? splitText(s.resource.text) : [];
  });
  protected readonly saved = signal<ReadonlySet<string>>(new Set());
  protected readonly selection = signal<Selection | null>(null);
  protected readonly save = signal<SaveState>({ status: 'idle' });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    forkJoin({ resource: this.api.resource(this.id), words: this.api.words() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ resource, words }) => {
          this.saved.set(new Set(words.map((w) => wordKey(w.word))));
          this.state.set({ status: 'ready', resource });
        },
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  protected isSaved(word: string): boolean {
    return this.saved().has(wordKey(word));
  }

  protected isSelected(word: string, sentence: string): boolean {
    const s = this.selection();
    return s !== null && s.word === word && s.sentence === sentence;
  }

  protected pick(word: string, sentence: string): void {
    this.selection.set({ word, sentence });
    this.save.set({ status: 'idle' });
  }

  protected close(): void {
    this.selection.set(null);
    this.save.set({ status: 'idle' });
  }

  protected keep(): void {
    const selection = this.selection();
    if (!selection || this.save().status === 'saving') {
      return;
    }

    this.save.set({ status: 'saving' });
    this.api
      .saveWord({ word: selection.word, sentence: selection.sentence, resource_id: this.id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (word) => {
          this.saved.update((set) => new Set([...set, wordKey(selection.word)]));
          this.save.set({ status: 'saved', word });
        },
        error: (e: unknown) => this.save.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }
}
