import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { DayCountDto } from '../../core/api/progress-models';
import { formatDay, formatShortDay, niceMax, plural } from './progress-format';

/** Histogramme des cartes révisées par jour (une série : pas de légende). Infobulle au survol et au clavier. */
@Component({
  selector: 'app-daily-chart',
  standalone: false,
  templateUrl: './daily-chart.html',
  styleUrl: './daily-chart.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DailyChart {
  readonly days = input.required<DayCountDto[]>();

  protected readonly active = signal<number | null>(null);
  protected readonly max = computed(() => niceMax(this.days()));
  protected readonly ticks = computed(() => [this.max(), this.max() / 2, 0]);
  protected readonly bars = computed(() =>
    this.days().map((day) => ({
      ...day,
      height: (day.count / this.max()) * 100,
      label: `${formatDay(day.date)} : ${plural(day.count, 'carte', 'cartes')}`,
    })),
  );
  protected readonly axis = computed(() => {
    const days = this.days();
    return days.length === 0 ? [] : [days[0], days[Math.floor(days.length / 2)], days[days.length - 1]].map((d) => formatShortDay(d.date));
  });
  protected readonly tooltip = computed(() => {
    const index = this.active();
    const bar = index === null ? null : this.bars()[index];
    if (!bar) {
      return null;
    }

    const left = ((index! + 0.5) / this.bars().length) * 100;
    return { label: bar.label, left, align: left < 25 ? 'start' : left > 75 ? 'end' : 'center' };
  });
  protected readonly formatDay = formatDay;
}
