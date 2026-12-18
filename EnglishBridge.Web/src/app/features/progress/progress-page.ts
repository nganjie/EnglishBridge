import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ProgressApi } from '../../core/api/progress-api';
import { DashboardDto, PeriodStatsDto, formatStudyTime } from '../../core/api/progress-models';
import { Tone } from '../../shared/ui/tone';
import { loadOn, plural } from './progress-format';

interface Stat {
  label: string;
  value: string;
  icon: string;
  tone: Tone;
  delta: string | null;
  deltaTone: Tone;
}

/** Progression : semaine, 30 derniers jours, régularité, mots, niveaux, domaines, points faibles et tests (spec tableau-de-bord). */
@Component({
  selector: 'app-progress-page',
  standalone: false,
  templateUrl: './progress-page.html',
  styleUrl: './progress-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProgressPage {
  private readonly api = inject(ProgressApi);
  private readonly attempt = signal(0);

  protected readonly state = loadOn(this.attempt, () => this.api.dashboard());
  protected readonly dashboard = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.data : null;
  });
  protected readonly stats = computed(() => {
    const d = this.dashboard();
    return d ? buildStats(d) : [];
  });
  protected readonly formatStudyTime = formatStudyTime;
  protected readonly plural = plural;
  protected readonly weekDays = [0, 1, 2, 3, 4, 5, 6];

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}

function hasActivity(period: PeriodStatsDto): boolean {
  return period.cards_reviewed + period.new_items + period.study_seconds > 0;
}

function signed(value: number, unit = ''): string {
  return `${value > 0 ? '+' : value < 0 ? '−' : '±'}${Math.abs(value)}${unit}`;
}

/** Quatre chiffres clés et leur évolution sur les 30 jours d'avant ; pas d'évolution si la période d'avant est vide (T2, T3). */
export function buildStats(d: DashboardDto): Stat[] {
  const { current: now, previous: before } = d;
  const compare = hasActivity(before);
  const tone = (diff: number): Tone => (diff < 0 ? 'neutral' : 'mint');
  const cardsDiff = before.cards_reviewed === 0 ? null : Math.round(((now.cards_reviewed - before.cards_reviewed) * 100) / before.cards_reviewed);
  const rateDiff = now.success_rate !== null && before.success_rate !== null ? now.success_rate - before.success_rate : null;
  const newDiff = now.new_items - before.new_items;
  const minutesDiff = Math.floor(now.study_seconds / 60) - Math.floor(before.study_seconds / 60);
  return [
    {
      label: 'cartes révisées', value: `${now.cards_reviewed}`, icon: 'layers', tone: 'violet',
      delta: compare && cardsDiff !== null ? signed(cardsDiff, ' %') : null, deltaTone: tone(cardsDiff ?? 0),
    },
    {
      label: 'taux de réussite', value: now.success_rate === null ? '—' : `${now.success_rate} %`, icon: 'circle-check', tone: 'mint',
      delta: compare && rateDiff !== null ? signed(rateDiff, ' pts') : null, deltaTone: tone(rateDiff ?? 0),
    },
    {
      label: 'nouveaux mots', value: `${now.new_items}`, icon: 'sparkles', tone: 'sun',
      delta: compare ? signed(newDiff) : null, deltaTone: tone(newDiff),
    },
    {
      label: 'temps d’étude', value: formatStudyTime(now.study_seconds), icon: 'clock', tone: 'sky',
      delta: compare ? signed(minutesDiff, ' min') : null, deltaTone: tone(minutesDiff),
    },
  ];
}
