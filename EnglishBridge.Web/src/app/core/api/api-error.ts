import { HttpErrorResponse } from '@angular/common/http';
import { ApiResponse } from './models';

/** Refus de l'API : code stable, détails par champ et donnée éventuelle (élément existant d'un doublon). */
export class ApiError<T = unknown> extends Error {
  constructor(
    readonly code: string,
    readonly status: number,
    readonly details: Readonly<Record<string, string>> = {},
    readonly data: T | null = null,
  ) {
    super(code);
  }

  static from<T>(error: unknown): ApiError<T> {
    if (error instanceof ApiError) {
      return error as ApiError<T>;
    }

    if (error instanceof HttpErrorResponse) {
      const body = error.error as Partial<ApiResponse<T>> | null;
      if (body && typeof body === 'object' && typeof body.error_code === 'string') {
        return new ApiError<T>(
          body.error_code,
          error.status,
          (body.details as Record<string, string> | undefined) ?? {},
          (body.data as T | undefined) ?? null,
        );
      }

      return new ApiError<T>(error.status === 0 ? 'network.unreachable' : 'server.unexpected', error.status);
    }

    return new ApiError<T>('server.unexpected', 0);
  }
}

const MESSAGES: Readonly<Record<string, string>> = {
  'content.duplicate': 'Cet élément existe déjà dans ce thème.',
  'content.example_required': 'Ajoutez au moins un exemple.',
  'content.not_empty': "Supprimez d'abord son contenu.",
  'content.name_taken': 'Ce nom est déjà utilisé.',
  'content.not_found': "Ce contenu n'existe plus.",
  'content.parent_not_found': "Le domaine ou le thème choisi n'existe plus.",
  'content.invalid_order': "L'ordre a changé entre-temps. Rechargez la page.",
  'content.concurrent_update': 'Ce contenu a été modifié entre-temps. Rechargez-le avant de recommencer.',
  'content.invalid_status': 'Ce contenu a déjà ce statut.',
  'validation.invalid': 'Certains champs sont à corriger.',
  'import.invalid': 'Le fichier contient des erreurs : rien n’a été importé.',
  'network.unreachable': "L'API ne répond pas.",
  'server.unexpected': 'Erreur inattendue du serveur.',
};

export const FIELD_MESSAGES: Readonly<Record<string, string>> = {
  required: 'Obligatoire',
  too_long: 'Trop long',
  invalid: 'Valeur invalide',
  'content.example_required': 'Au moins un exemple',
};

export function errorMessage(code: string): string {
  return MESSAGES[code] ?? MESSAGES['server.unexpected']!;
}
