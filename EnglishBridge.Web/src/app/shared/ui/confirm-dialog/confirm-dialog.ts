import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

export interface ConfirmDialogData {
  title: string;
  message: string;
  confirmLabel: string;
  /** Icône du bouton de confirmation (nom Lucide enregistré) ; une corbeille par défaut. */
  icon?: string;
}

@Component({
  selector: 'app-confirm-dialog',
  standalone: false,
  template: `
    <div class="dialog" role="alertdialog" aria-labelledby="confirm-title" aria-describedby="confirm-message">
      <h2 id="confirm-title" class="dialog__title">{{ data.title }}</h2>
      <p id="confirm-message" class="dialog__message">{{ data.message }}</p>
      <div class="dialog__actions">
        <button type="button" class="dialog__cancel" (click)="close(false)">Annuler</button>
        <button type="button" class="dialog__confirm" cdkFocusInitial (click)="close(true)">
          <svg [lucideIcon]="data.icon ?? 'trash-2'" aria-hidden="true"></svg>{{ data.confirmLabel }}
        </button>
      </div>
    </div>
  `,
  styleUrl: './confirm-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmDialog {
  protected readonly data = inject<ConfirmDialogData>(DIALOG_DATA);
  private readonly dialogRef = inject<DialogRef<boolean>>(DialogRef);

  protected close(confirmed: boolean): void {
    this.dialogRef.close(confirmed);
  }
}
