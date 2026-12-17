import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

export interface ConfirmDialogData {
  title: string;
  message: string;
  confirmLabel: string;
}

@Component({
  selector: 'app-confirm-dialog',
  standalone: false,
  template: `
    <div class="dialog" role="alertdialog" aria-labelledby="confirm-title" aria-describedby="confirm-message">
      <h2 id="confirm-title" class="dialog__title">{{ data.title }}</h2>
      <p id="confirm-message">{{ data.message }}</p>
      <div class="dialog__actions">
        <button type="button" class="btn" (click)="close(false)">Annuler</button>
        <button type="button" class="btn btn--danger" cdkFocusInitial (click)="close(true)">
          <svg lucideTrash2 aria-hidden="true"></svg>{{ data.confirmLabel }}
        </button>
      </div>
    </div>
  `,
  styles: `
    .dialog {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      width: min(26rem, calc(100vw - 2rem));
      padding: var(--space-6);
      border-radius: var(--radius-md);
      background: var(--color-surface);
      box-shadow: 0 8px 24px rgb(0 0 0 / 0.18);
    }
    .dialog__title { font-size: var(--font-size-lg); font-weight: 600; }
    .dialog__actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: var(--space-2); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmDialog {
  protected readonly data = inject<ConfirmDialogData>(DIALOG_DATA);
  private readonly dialogRef = inject<DialogRef<boolean>>(DialogRef);

  protected close(confirmed: boolean): void {
    this.dialogRef.close(confirmed);
  }
}
