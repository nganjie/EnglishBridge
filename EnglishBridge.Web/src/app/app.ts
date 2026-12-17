import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { map, startWith, switchMap } from 'rxjs';
import { ApiHealth, HealthService } from './core/api/health-service';

type HealthState = ApiHealth | 'checking';

@Component({
  selector: 'app-root',
  standalone: false,
  templateUrl: './app.html',
  styleUrl: './app.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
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
