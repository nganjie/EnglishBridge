import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Initiales de l'utilisateur sur une pastille. */
@Component({
  selector: 'app-avatar',
  standalone: false,
  template: `{{ initials() }}`,
  styleUrl: './avatar.scss',
  host: { role: 'img', '[attr.aria-label]': 'name()', '[style.--size]': 'size() + "px"' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Avatar {
  readonly name = input.required<string>();
  readonly size = input(44);

  protected readonly initials = computed(() =>
    this.name()
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part.charAt(0).toUpperCase())
      .join(''),
  );
}
