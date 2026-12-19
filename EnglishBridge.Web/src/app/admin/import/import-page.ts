import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiError, FIELD_MESSAGES, errorMessage } from '../../core/api/api-error';
import { ImportReport } from '../../core/api/content-models';
import { datedFileName, downloadJson } from '../../core/download';
import { AdminContentService } from '../services/admin-content-service';

/** Import d'un document JSON : vérification à blanc, rapport, puis import. */
@Component({
  selector: 'app-import-page',
  standalone: false,
  templateUrl: './import-page.html',
  styleUrl: './import-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportPage {
  private readonly content = inject(AdminContentService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly text = signal('');
  protected readonly report = signal<ImportReport | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly exporting = signal(false);
  /** Texte dont la vérification à blanc n'a trouvé aucune erreur : seul lui peut être importé. */
  protected readonly checkedText = signal<string | null>(null);

  protected setText(value: string): void {
    this.text.set(value);
    this.report.set(null);
    this.error.set(null);
  }

  protected async loadFile(input: HTMLInputElement): Promise<void> {
    const file = input.files?.[0];
    if (file) {
      this.setText(await file.text());
      input.value = '';
    }
  }

  protected run(dryRun: boolean): void {
    let document: unknown;
    try {
      document = JSON.parse(this.text());
    } catch {
      this.report.set(null);
      this.error.set('Le texte n’est pas un JSON valide.');
      return;
    }

    const text = this.text();
    this.busy.set(true);
    this.error.set(null);
    this.content
      .importContent(document, dryRun)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (report) => {
          this.busy.set(false);
          this.report.set(report);
          this.checkedText.set(dryRun ? text : null);
        },
        error: (e: unknown) => {
          this.busy.set(false);
          const error = ApiError.from<ImportReport>(e);
          this.error.set(errorMessage(error.code));
          this.report.set(error.data);
          this.checkedText.set(null);
        },
      });
  }

  protected exportContent(): void {
    this.exporting.set(true);
    this.error.set(null);
    this.content
      .exportContent()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (document) => {
          this.exporting.set(false);
          downloadJson(document, datedFileName('englishbridge-contenu'));
        },
        error: (e: unknown) => {
          this.exporting.set(false);
          this.error.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  protected fieldMessage(code: string): string {
    return FIELD_MESSAGES[code] ?? errorMessage(code);
  }
}
