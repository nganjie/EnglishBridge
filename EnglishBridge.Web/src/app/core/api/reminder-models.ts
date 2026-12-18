/** Réglages des rappels et appareils abonnés (spec rappels, N3 à N5). */
export interface ReminderSettingsDto {
  /** Clés VAPID configurées sur le serveur : sans elles, pas de rappel. */
  available: boolean;
  public_key: string | null;
  enabled: boolean;
  /** Heure locale, « HH:mm ». */
  time: string;
  /** Jours du rappel, 1 = lundi … 7 = dimanche. */
  days: number[];
  time_zone: string;
  weekly_report: boolean;
  devices: PushDeviceDto[];
}

export interface PushDeviceDto {
  id: string;
  endpoint: string;
  user_agent: string | null;
  created_at: string;
}

export interface UpdateReminderSettingsRequest {
  enabled: boolean;
  time: string;
  days: number[];
  time_zone: string;
  weekly_report: boolean;
}

/** Abonnement tel que le navigateur le donne (PushSubscription.toJSON()). */
export interface SubscribeRequest {
  endpoint: string;
  keys: { p256dh: string; auth: string };
  user_agent: string | null;
}

export interface PushTestDto {
  delivered: number;
  devices: number;
}
