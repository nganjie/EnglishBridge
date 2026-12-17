import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideLucideIcons } from '@lucide/angular';
import { NAMED_ICONS } from './icons';

/**
 * Monte un composant hôte de test avec les icônes nommées.
 * Le module de test (qui déclare l'hôte et importe SharedModule) doit être écrit dans le fichier de test :
 * la compilation AOT ne connaît que les modules déclarés statiquement.
 */
export async function renderHost<T>(host: Type<T>, module: Type<unknown>) {
  TestBed.configureTestingModule({ imports: [module], providers: [provideLucideIcons(...NAMED_ICONS)] });
  const fixture = TestBed.createComponent(host);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;
  return { fixture, el, component: fixture.componentInstance };
}
