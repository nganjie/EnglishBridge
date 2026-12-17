import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { UserSummaryDto } from '../../core/auth/account-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminModule } from '../admin-module';
import { UsersPage } from './users-page';

const user = (id: string, extra: Partial<UserSummaryDto> = {}): UserSummaryDto => ({
  id,
  email: `${id}@example.com`,
  display_name: `Compte ${id}`,
  is_admin: false,
  is_disabled: false,
  created_at: '2026-12-01T10:00:00Z',
  last_login_at: null,
  ...extra,
});

const page = (data: UserSummaryDto[]) => ({ success: true, data: { meta: { offset: 0, limit: 25, total: data.length }, data } });

describe('UsersPage', () => {
  let http: HttpTestingController;

  async function render() {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ConfirmService, useValue: { confirm: () => of(true) } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(UsersPage);
    await fixture.whenStable();
    http.expectOne('/api/admin/users?offset=0&limit=25').flush(page([user('a'), user('b', { is_disabled: true })]));
    await fixture.whenStable();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  afterEach(() => http.verify());

  it('liste les comptes ; un compte désactivé est signalé', async () => {
    const { el } = await render();
    const rows = el.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
    expect(rows[1]!.getAttribute('data-inactive')).toBe('true');
    expect(rows[0]!.textContent).toContain('a@example.com');
  });

  it('donne le rôle Admin ; un refus remet le commutateur et affiche la raison', async () => {
    const { fixture, el } = await render();
    const adminSwitch = el.querySelectorAll<HTMLInputElement>('tbody tr')[0]!.querySelector<HTMLInputElement>('input[role=switch]')!;
    adminSwitch.click();
    const ok = http.expectOne('/api/admin/users/a/admin');
    expect(ok.request.body).toEqual({ is_admin: true });
    ok.flush({ success: true, data: user('a', { is_admin: true }) });
    await fixture.whenStable();
    expect(adminSwitch.checked).toBe(true);

    adminSwitch.click();
    http.expectOne('/api/admin/users/a/admin').flush({ success: false, error_code: 'account.last_admin' }, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();
    expect(el.querySelector('[role=alert]')?.textContent).toContain('au moins un administrateur');
    expect(adminSwitch.checked).toBe(true);
  });

  it('réinitialise un mot de passe et affiche le mot de passe temporaire une fois', async () => {
    const { fixture, el } = await render();
    el.querySelector<HTMLButtonElement>('button[title="Réinitialiser le mot de passe"]')!.click();
    http.expectOne('/api/admin/users/a/reset-password').flush({ success: true, data: { temporary_password: 'Abcdefgh234567' } });
    await fixture.whenStable();

    expect(el.querySelector('.secret')?.textContent).toBe('Abcdefgh234567');
  });
});
