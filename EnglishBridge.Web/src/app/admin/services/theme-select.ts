import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';
import { DomainTreeDto } from '../../core/api/content-models';

/** Choix d'un thème, regroupé par domaine. */
@Component({
  selector: 'app-theme-select',
  standalone: false,
  template: `
    <select class="input" [id]="selectId()" [ngModel]="value()" (ngModelChange)="value.set($event || null)" [attr.aria-invalid]="invalid() || null">
      @if (allowEmpty()) {
        <option [ngValue]="null">{{ emptyLabel() }}</option>
      }
      @for (domain of tree(); track domain.id) {
        <optgroup [label]="domain.name">
          @for (theme of domain.themes; track theme.id) {
            <option [ngValue]="theme.id">{{ theme.name }}</option>
          }
        </optgroup>
      }
    </select>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ThemeSelect {
  readonly tree = input.required<DomainTreeDto[]>();
  readonly selectId = input<string>('theme');
  readonly allowEmpty = input(true);
  readonly emptyLabel = input('Tous les thèmes');
  readonly invalid = input(false);
  readonly value = model<string | null>(null);
}
