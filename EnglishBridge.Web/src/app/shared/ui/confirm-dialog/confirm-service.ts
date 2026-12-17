import { Dialog } from '@angular/cdk/dialog';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ConfirmDialog, ConfirmDialogData } from './confirm-dialog';

/** Demande de confirmation avant une action destructrice. */
@Injectable({ providedIn: 'root' })
export class ConfirmService {
  private readonly dialog = inject(Dialog);

  confirm(data: ConfirmDialogData): Observable<boolean> {
    return this.dialog
      .open<boolean, ConfirmDialogData>(ConfirmDialog, { data, backdropClass: 'dialog-backdrop' })
      .closed.pipe(map((result) => result === true));
  }
}
