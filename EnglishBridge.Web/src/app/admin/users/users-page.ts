import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, debounceTime, distinctUntilChanged, filter, of, switchMap, tap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { PaginatedResponse } from '../../core/api/content-models';
import { UserSummaryDto } from '../../core/auth/account-models';
import { AuthService } from '../../core/auth/auth-service';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminUsersService, UserQuery } from '../services/admin-users-service';

/** Comptes : recherche, rôle Admin, désactivation, mot de passe temporaire (spec comptes, C10). */
@Component({
  selector: 'app-users-page',
  standalone: false,
  templateUrl: './users-page.html',
  styleUrl: './users-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPage {
  private readonly users = inject(AdminUsersService);
  private readonly confirmService = inject(ConfirmService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly myId = inject(AuthService).profile()?.id ?? null;
  protected readonly search = signal('');
  protected readonly query = signal<UserQuery>({ q: null, offset: 0, limit: 25 });
  protected readonly page = signal<PaginatedResponse<UserSummaryDto> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly temporary = signal<{ name: string; password: string } | null>(null);
  protected readonly busyId = signal<string | null>(null);
  protected readonly dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });

  constructor() {
    toObservable(this.search)
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((q) => this.query.update((current) => ({ ...current, q: q.trim() || null, offset: 0 })));

    toObservable(this.query)
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap((query) =>
          this.users.list(query).pipe(
            catchError((e: unknown) => {
              this.error.set(errorMessage(ApiError.from(e).code));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((page) => {
        this.loading.set(false);
        if (page) {
          this.error.set(null);
          this.page.set(page);
        }
      });
  }

  protected setOffset(offset: number): void {
    this.query.update((q) => ({ ...q, offset }));
  }

  protected formatDate(value: string | null): string {
    return value ? this.dateFormat.format(new Date(value)) : 'Jamais';
  }

  protected setAdmin(user: UserSummaryDto, toggle: HTMLInputElement): void {
    this.apply(toggle, this.users.setAdmin(user.id, toggle.checked));
  }

  /** Le commutateur montre « compte actif » : coché = réactiver. */
  protected setActive(user: UserSummaryDto, toggle: HTMLInputElement): void {
    this.apply(toggle, this.users.setDisabled(user.id, !toggle.checked));
  }

  protected resetPassword(user: UserSummaryDto): void {
    this.temporary.set(null);
    this.confirmService
      .confirm({
        title: 'Réinitialiser le mot de passe',
        message: `${user.display_name} sera déconnecté et devra choisir un nouveau mot de passe à sa prochaine connexion.`,
        confirmLabel: 'Réinitialiser',
        icon: 'key-round',
      })
      .pipe(
        filter(Boolean),
        tap(() => this.busyId.set(user.id)),
        switchMap(() => this.users.resetPassword(user.id)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (password) => {
          this.busyId.set(null);
          this.temporary.set({ name: user.display_name, password });
        },
        error: (e: unknown) => this.fail(e),
      });
  }

  private apply(toggle: HTMLInputElement, request: ReturnType<AdminUsersService['setAdmin']>): void {
    this.error.set(null);
    this.busyId.set(toggle.dataset['userId'] ?? null);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (updated) => {
        this.busyId.set(null);
        this.page.update((p) => p && { ...p, data: p.data.map((u) => (u.id === updated.id ? updated : u)) });
      },
      error: (e: unknown) => {
        this.fail(e);
        // Refusé : le commutateur revient à l'état réel.
        toggle.checked = !toggle.checked;
      },
    });
  }

  private fail(e: unknown): void {
    this.busyId.set(null);
    this.error.set(errorMessage(ApiError.from(e).code));
  }
}
