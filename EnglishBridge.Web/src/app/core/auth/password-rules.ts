import { AbstractControl, ValidationErrors } from '@angular/forms';

/** Longueur minimale d'un mot de passe (spec comptes, C6) ; l'API refuse aussi les mots de passe courants. */
export const PASSWORD_MIN_LENGTH = 8;

/** Validateur de groupe : `next` et `confirm` identiques, sinon erreur `mismatch`. */
export function samePasswords(group: AbstractControl): ValidationErrors | null {
  return group.get('next')?.value === group.get('confirm')?.value ? null : { mismatch: true };
}
