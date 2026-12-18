import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { ReminderApi } from '../../core/api/reminder-api';
import { ReminderSettingsDto } from '../../core/api/reminder-models';
import { PushService } from '../../core/push/push-service';

type Feedback = { kind: 'success' | 'danger'; message: string } | null;

const DAY_LABELS = [
  { day: 1, short: 'L', name: 'lundi' },
  { day: 2, short: 'M', name: 'mardi' },
  { day: 3, short: 'M', name: 'mercredi' },
  { day: 4, short: 'J', name: 'jeudi' },
  { day: 5, short: 'V', name: 'vendredi' },
  { day: 6, short: 'S', name: 'samedi' },
  { day: 7, short: 'D', name: 'dimanche' },
];

/** Heures proposées, par pas de 15 minutes. */
const TIMES = Array.from({ length: 96 }, (_, i) => `${String(Math.floor(i / 4)).padStart(2, '0')}:${String((i % 4) * 15).padStart(2, '0')}`);

/** Bloc « Rappels » du profil : rappel quotidien, bilan du lundi, appareil abonné, essai (spec rappels, N3 à N5). */
@Component({
  selector: 'app-reminder-settings',
  standalone: false,
  templateUrl: './reminder-settings.html',
  styleUrl: './reminder-settings.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReminderSettings implements OnInit {
  private readonly api = inject(ReminderApi);
  private readonly push = inject(PushService);

  protected readonly days = DAY_LABELS;
  protected readonly times = TIMES;
  protected readonly settings = signal<ReminderSettingsDto | null>(null);
  protected readonly loadError = signal(false);
  protected readonly endpoint = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly feedback = signal<Feedback>(null);

  protected readonly deviceOn = computed(() => {
    const endpoint = this.endpoint();
    return !!endpoint && !!this.settings()?.devices.some((d) => d.endpoint === endpoint);
  });

  /** Raison pour laquelle cet appareil ne peut pas recevoir de rappel, ou rien. */
  protected readonly blocker = computed(() => {
    const settings = this.settings();
    if (settings && !settings.available) {
      return 'Les rappels ne sont pas encore activés sur ce serveur.';
    }

    switch (this.push.permission()) {
      case 'unsupported':
        return 'Ce navigateur ne reçoit pas de notifications. Sur iPhone, ajoute d’abord EnglishBridge à l’écran d’accueil.';
      case 'denied':
        return 'Les notifications sont bloquées pour ce site : autorise-les dans les réglages du navigateur.';
      default:
        return null;
    }
  });

  ngOnInit(): void {
    this.api.settings().subscribe({
      next: (settings) => this.settings.set(settings),
      error: () => this.loadError.set(true),
    });
    void this.push.currentEndpoint().then((endpoint) => this.endpoint.set(endpoint));
  }

  protected setEnabled(enabled: boolean): void {
    void this.save({ enabled }, enabled);
  }

  protected setWeeklyReport(weeklyReport: boolean): void {
    void this.save({ weekly_report: weeklyReport }, weeklyReport);
  }

  protected setTime(time: string): void {
    void this.save({ time }, false);
  }

  protected toggleDay(day: number): void {
    const current = this.settings()?.days ?? [];
    const days = current.includes(day) ? current.filter((d) => d !== day) : [...current, day].sort();
    if (days.length > 0) {
      void this.save({ days }, false);
    }
  }

  protected async enableDevice(): Promise<void> {
    const settings = this.settings();
    if (!settings?.public_key || this.busy()) {
      return;
    }

    await this.run(async () => {
      this.settings.set(await this.push.subscribe(settings.public_key!));
      this.endpoint.set(await this.push.currentEndpoint());
      return 'Cet appareil recevra tes rappels.';
    });
  }

  protected async disableDevice(): Promise<void> {
    await this.run(async () => {
      const settings = await this.push.unsubscribe();
      if (settings) {
        this.settings.set(settings);
      }

      this.endpoint.set(null);
      return 'Cet appareil ne recevra plus de rappel.';
    });
  }

  protected async sendTest(): Promise<void> {
    await this.run(async () => {
      const result = await firstValueFrom(this.api.sendTest());
      return result.delivered > 0
        ? `Notification envoyée à ${result.delivered} appareil${result.delivered > 1 ? 's' : ''}.`
        : 'La notification n’a pu être remise à aucun appareil.';
    });
  }

  protected isDayOn(day: number): boolean {
    return this.settings()?.days.includes(day) ?? false;
  }

  /** Enregistre un changement ; activer un rappel abonne aussi cet appareil s'il ne l'est pas encore. */
  private async save(change: Partial<Pick<ReminderSettingsDto, 'enabled' | 'time' | 'days' | 'weekly_report'>>, subscribe: boolean): Promise<void> {
    const current = this.settings();
    if (!current) {
      return;
    }

    const next = { ...current, ...change };
    this.settings.set(next);
    await this.run(async () => {
      this.settings.set(
        await firstValueFrom(
          this.api.update({
            enabled: next.enabled,
            time: next.time,
            days: next.days,
            time_zone: Intl.DateTimeFormat().resolvedOptions().timeZone || next.time_zone,
            weekly_report: next.weekly_report,
          }),
        ),
      );
      if (subscribe && !this.deviceOn() && !this.blocker() && next.public_key) {
        this.settings.set(await this.push.subscribe(next.public_key));
        this.endpoint.set(await this.push.currentEndpoint());
      }

      return null;
    }, () => {
      // Le serveur n'a pas enregistré le changement : l'écran revient à l'état précédent.
      if (this.settings() === next) {
        this.settings.set(current);
      }
    });
  }

  private async run(action: () => Promise<string | null>, onError?: () => void): Promise<void> {
    this.busy.set(true);
    this.feedback.set(null);
    try {
      const message = await action();
      if (message) {
        this.feedback.set({ kind: 'success', message });
      }
    } catch (error: unknown) {
      onError?.();
      this.feedback.set({ kind: 'danger', message: describe(error) });
    } finally {
      this.busy.set(false);
    }
  }
}

function describe(error: unknown): string {
  if (error instanceof ApiError) {
    return errorMessage(error.code);
  }

  return 'Les notifications n’ont pas pu être activées sur cet appareil.';
}
