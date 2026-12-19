import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';

export type WritingTab = 'dictee' | 'redaction';

/** Page « Écrire » (spec dictee-ecriture, DE1) : onglets Dictée et Rédaction, choisis par `?onglet=`. */
@Component({
  selector: 'app-writing-page',
  standalone: false,
  templateUrl: './writing-page.html',
  styleUrl: './writing-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WritingPage {
  protected readonly tab = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map((params): WritingTab => (params.get('onglet') === 'redaction' ? 'redaction' : 'dictee'))),
    { initialValue: 'dictee' as WritingTab },
  );
}
