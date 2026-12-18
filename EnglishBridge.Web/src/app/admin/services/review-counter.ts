import { Injectable, inject, signal } from '@angular/core';
import { AdminContentService } from './admin-content-service';

/** Nombre de contenus « à vérifier », affiché dans la navigation et rafraîchi après chaque décision. */
@Injectable({ providedIn: 'root' })
export class ReviewCounter {
  private readonly content = inject(AdminContentService);

  readonly pending = signal<number | null>(null);

  refresh(): void {
    this.content.countReview().subscribe({
      next: (count) => this.pending.set(count.items + count.lessons + count.exercises),
      error: () => this.pending.set(null),
    });
  }
}
