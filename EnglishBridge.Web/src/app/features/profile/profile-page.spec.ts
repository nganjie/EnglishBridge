import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/auth/auth-service';
import { provideFakeSwPush } from '../../core/push/push-testing';
import { ProfileModule } from './profile-module';
import { ProfilePage } from './profile-page';

describe('ProfilePage', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [ProfileModule],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideFakeSwPush()],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const login = firstValueFrom(TestBed.inject(AuthService).login({ email: 'a@b.c', password: 'x', remember_me: true }));
    http.expectOne('/api/account/login').flush({
      success: true,
      data: {
        access_token: 't',
        expires_at: new Date(Date.now() + 2 * 24 * 3_600_000).toISOString(),
        profile: { id: 'u', email: 'a@b.c', display_name: 'Alex', starting_level: 'a2', roles: ['Learner'], must_change_password: false },
      },
    });
    await login;
    const fixture = TestBed.createComponent(ProfilePage);
    await fixture.whenStable();
    http.expectOne('/api/reminders').flush({ success: true, data: { available: false, public_key: null, enabled: false, time: '19:00', days: [1, 2, 3, 4, 5, 6, 7], time_zone: 'UTC', weekly_report: false, devices: [] } });
    await fixture.whenStable();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    return { fixture, el: fixture.nativeElement as HTMLElement, http, navigate };
  }

  it('affiche le compte et enregistre le prénom et le niveau', async () => {
    const { fixture, el, http } = await render();
    expect(el.querySelector('.profile__name')?.textContent).toBe('Alex');
    expect(el.textContent).toContain('Niveau A2 · Élémentaire');

    const name = el.querySelector<HTMLInputElement>('#displayName')!;
    name.value = 'Sam';
    name.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('form .panel__submit')!.click();
    const request = http.expectOne('/api/account/me');
    expect(request.request.body).toEqual({ display_name: 'Sam', starting_level: 'a2' });
    request.flush({ success: true, data: { id: 'u', email: 'a@b.c', display_name: 'Sam', starting_level: 'a2', roles: ['Learner'], must_change_password: false } });
    await fixture.whenStable();

    expect(el.querySelector('.profile__name')?.textContent).toBe('Sam');
    expect(el.querySelector('[role=status]')?.textContent).toContain('Profil enregistré.');
    http.verify();
  });

  it('supprime le compte après confirmation par mot de passe, puis revient à la connexion', async () => {
    const { fixture, el, http, navigate } = await render();
    el.querySelector<HTMLButtonElement>('.row__danger')!.click();
    await fixture.whenStable();
    const password = el.querySelector<HTMLInputElement>('#delete-password')!;
    password.value = 'my-password';
    password.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    el.querySelector<HTMLButtonElement>('.panel__confirm button[type=submit]')!.click();

    const request = http.expectOne('/api/account/me');
    expect(request.request.method).toBe('DELETE');
    expect(request.request.body).toEqual({ password: 'my-password' });
    request.flush({ success: true });
    expect(navigate).toHaveBeenCalledWith('/connexion');
    http.verify();
  });

  it('exporte mes données dans un fichier JSON daté', async () => {
    const { fixture, el, http } = await render();
    const createUrl = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:x');
    const revoke = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

    const button = [...el.querySelectorAll<HTMLButtonElement>('.row__action')].find((b) => b.textContent?.includes('Exporter'))!;
    button.click();
    http.expectOne({ method: 'GET', url: '/api/account/export' }).flush({ success: true, data: { profile: { email: 'a@b.c' } } });
    await fixture.whenStable();

    expect(createUrl).toHaveBeenCalledTimes(1);
    expect(click).toHaveBeenCalledTimes(1);
    expect((click.mock.contexts[0] as HTMLAnchorElement).download).toMatch(/^englishbridge-mes-donnees-\d{4}-\d{2}-\d{2}\.json$/);
    expect(revoke).toHaveBeenCalledWith('blob:x');
    http.verify();
  });
});
