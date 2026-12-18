import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { DayCountDto } from '../../core/api/progress-models';
import { formatDay, plural } from './progress-format';

/** Calendrier de régularité sur 12 semaines (lundi en haut), intensité en une seule teinte (T4). */
@Component({
  selector: 'app-activity-calendar',
  standalone: false,
  templateUrl: './activity-calendar.html',
  styleUrl: './activity-calendar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActivityCalendar {
  readonly days = input.required<DayCountDto[]>();
  readonly record = input.required<number>();

  protected readonly weekdays = ['L', '', 'M', '', 'V', '', 'D'];
  protected readonly scale = [0, 1, 2, 3, 4];
  protected readonly cells = computed(() => {
    const max = Math.max(0, ...this.days().map((d) => d.count));
    return this.days().map((day) => ({
      date: day.date,
      level: day.count === 0 ? 0 : Math.min(4, Math.ceil((day.count / max) * 4)),
      label: `${formatDay(day.date)} : ${day.count === 0 ? 'aucune activité' : plural(day.count, 'activité', 'activités')}`,
    }));
  });
  protected readonly activeDays = computed(() => this.days().filter((d) => d.count > 0).length);
  protected readonly summary = computed(() => `${plural(this.activeDays(), 'jour actif', 'jours actifs')} sur ${this.days().length}`);
  protected readonly plural = plural;
}
