import { Signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Observable, catchError, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { DayCountDto } from '../../core/api/progress-models';

const DAY_FORMAT = new Intl.DateTimeFormat('fr-FR', { weekday: 'short', day: 'numeric', month: 'short', timeZone: 'UTC' });
const SHORT_FORMAT = new Intl.DateTimeFormat('fr-FR', { day: 'numeric', month: 'short', timeZone: 'UTC' });

/** Jour local reçu de l'API (AAAA-MM-JJ), lu en UTC pour ne pas glisser d'un jour. */
export function parseDay(day: string): Date {
  return new Date(`${day}T00:00:00Z`);
}

export function formatDay(day: string): string {
  return DAY_FORMAT.format(parseDay(day));
}

export function formatShortDay(day: string): string {
  return SHORT_FORMAT.format(parseDay(day));
}

export function plural(count: number, one: string, many: string): string {
  return `${count} ${count > 1 ? many : one}`;
}

/** Haut d’axe arrondi : 1, 2, 5 × 10ⁿ, au moins 10 (graduations entières). */
export function niceMax(days: DayCountDto[]): number {
  const max = Math.max(10, ...days.map((d) => d.count));
  const magnitude = 10 ** Math.floor(Math.log10(max));
  const step = [1, 2, 5, 10].find((s) => s * magnitude >= max) ?? 10;
  return step * magnitude;
}

export type Load<T> = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; data: T };

/** Chargement relancé à chaque changement de `trigger` (réessayer, page suivante). À appeler en initialisation de champ. */
export function loadOn<T, K>(trigger: Signal<K>, source: (key: K) => Observable<T>): Signal<Load<T>> {
  return toSignal(
    toObservable(trigger).pipe(
      switchMap((key) =>
        source(key).pipe(
          map((data): Load<T> => ({ status: 'ready', data })),
          catchError((error: unknown) => of<Load<T>>({ status: 'error', message: errorMessage(ApiError.from(error).code) })),
          startWith<Load<T>>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as Load<T> },
  );
}
