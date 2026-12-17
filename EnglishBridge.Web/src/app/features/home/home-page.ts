import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { map, startWith, switchMap } from 'rxjs';
import { ApiHealth, HealthService } from '../../core/api/health-service';

type HealthState = ApiHealth | 'checking';

/** Page d'accueil provisoire (état de l'API), remplacée par le parcours d'apprentissage. */
@Component({
  selector: 'app-home-page',
  standalone: false,
  templateUrl: './home-page.html',
  styleUrl: './home-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage {
  private readonly healthService = inject(HealthService);
  private readonly attempt = signal(0);

  protected readonly health = toSignal(
    toObservable(this.attempt).pipe(
      switchMap(() =>
        this.healthService.check().pipe(
          map((state): HealthState => state),
          startWith<HealthState>('checking'),
        ),
      ),
    ),
    { initialValue: 'checking' as HealthState },
  );

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}
