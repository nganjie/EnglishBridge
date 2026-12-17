import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { signal } from '@angular/core';
import { ProfileDto } from './account-models';
import { adminGuard, guestGuard, learnerGuard } from './auth-guards';
import { AuthService } from './auth-service';

describe('gardes de route', () => {
  const profile = signal<ProfileDto | null>(null);
  const fakeAuth = {
    profile,
    isAuthenticated: () => profile() !== null,
    isAdmin: () => profile()?.roles.includes('Admin') ?? false,
  };

  function as(roles: ('Learner' | 'Admin')[] | null, mustChange = false): void {
    profile.set(roles && { id: 'u', email: 'e', display_name: 'n', starting_level: 'a1', roles, must_change_password: mustChange });
  }

  function run(guard: typeof learnerGuard, url: string): boolean | string {
    const result = TestBed.runInInjectionContext(() => guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot));
    return result instanceof UrlTree ? TestBed.inject(Router).serializeUrl(result) : (result as boolean);
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: AuthService, useValue: fakeAuth }] });
  });

  it('apprenant : visiteur renvoyé vers la connexion avec retour', () => {
    as(null);
    expect(run(learnerGuard, '/themes/t1')).toBe('/connexion?returnUrl=%2Fthemes%2Ft1');
    as(['Learner']);
    expect(run(learnerGuard, '/themes/t1')).toBe(true);
  });

  it('mot de passe temporaire : doit être changé d’abord', () => {
    as(['Learner'], true);
    expect(run(learnerGuard, '/')).toBe('/nouveau-mot-de-passe');
    expect(run(learnerGuard, '/nouveau-mot-de-passe')).toBe(true);
  });

  it('admin : un apprenant revient à l’accueil', () => {
    as(['Learner']);
    expect(run(adminGuard, '/admin')).toBe('/');
    as(['Learner', 'Admin']);
    expect(run(adminGuard, '/admin')).toBe(true);
    as(null);
    expect(run(adminGuard, '/admin')).toBe('/connexion?returnUrl=%2Fadmin');
  });

  it('visiteur : un compte connecté n’a rien à faire sur la connexion', () => {
    as(['Learner']);
    expect(run(guestGuard, '/connexion')).toBe('/');
    as(null);
    expect(run(guestGuard, '/connexion')).toBe(true);
  });
});
