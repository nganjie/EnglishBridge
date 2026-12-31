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
  'audit.not_latest': 'Seule la dernière action sur ce contenu peut être annulée.',
  'validation.invalid': 'Certains champs sont à corriger.',
  'account.email_taken': 'Un compte existe déjà avec cette adresse e-mail.',
  'account.invalid_credentials': 'E-mail ou mot de passe incorrect.',
  'account.locked': 'Trop de tentatives. Réessaie dans 15 minutes.',
  'account.disabled': 'Ce compte est désactivé.',
  'account.weak_password': 'Mot de passe trop faible : 8 caractères minimum, et pas un mot de passe courant.',
  'account.invalid_email': 'Adresse e-mail invalide.',
  'account.invalid_display_name': 'Indique un prénom de 60 caractères au plus.',
  'account.last_admin': 'Il doit rester au moins un administrateur actif.',
  'account.not_yourself': 'Cette action ne s’applique pas à ton propre compte.',
  'account.not_found': "Ce compte n'existe plus.",
  'media.invalid_file': 'Ce fichier n’est pas une image JPEG, PNG, WebP ou GIF.',
  'media.too_large': 'Cette image dépasse 5 Mo.',
  'account.email_unavailable': "L'envoi d'e-mails n'est pas disponible pour le moment. Réessaie plus tard ou contacte l'administrateur.",
  'account.invalid_reset_link': "Ce lien n'est plus valable : il a expiré ou a déjà servi. Demande un nouveau lien.",
  'auth.unauthenticated': 'Connecte-toi pour continuer.',
  'auth.invalid_token': 'Ta session a expiré. Reconnecte-toi.',
  'auth.forbidden': "Tu n'as pas accès à cette page.",
  'auth.too_many_requests': 'Trop de tentatives. Patiente une minute.',
  'study.card_not_found': "Cette carte n'existe plus.",
  'study.card_not_due': 'Cette carte a déjà été notée.',
  'study.item_not_found': "Cet élément n'est plus disponible.",
  'study.invalid_request': 'Réponse incomplète.',
  'study.lesson_not_found': "Ce mini-cours n'est plus disponible.",
  'reminder.invalid_request': 'Réglage invalide.',
  'reminder.unavailable': 'Les rappels ne sont pas activés sur ce serveur.',
  'reminder.no_device': "Aucun appareil n'est abonné : active d'abord les notifications sur cet appareil.",
  'writing.invalid_request': 'Texte ou sujet invalide.',
  'writing.not_found': 'Introuvable.',
  'writing.unavailable': "La correction n'est pas activée sur ce serveur.",
  'writing.daily_limit': 'Tu as atteint la limite de corrections du jour. Reviens demain.',
  'writing.correction_failed': "La correction n'a pas abouti. Réessaie dans un instant.",
  'conversation.invalid_request': 'Réplique ou situation invalide.',
  'conversation.not_found': 'Conversation introuvable.',
  'conversation.unavailable': "Les conversations ne sont pas activées sur ce serveur.",
  'conversation.daily_limit': 'Tu as atteint la limite de répliques du jour. Reviens demain.',
  'conversation.ended': 'Cette conversation est terminée.',
  'conversation.reply_failed': "L'IA n'a pas pu répondre. Réessaie dans un instant.",
  'mistake.not_found': 'Ce piège a déjà été retiré.',
  'immersion.not_found': "Cette ressource n'est plus disponible.",
  'immersion.word_not_found': 'Ce mot a déjà été retiré.',
  'test.not_found': "Ce test n'existe plus.",
  'test.not_available': "Ce test n'est pas encore disponible.",
  'test.already_finished': 'Ce test est déjà terminé.',
  'test.invalid_request': 'Réponse invalide.',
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
