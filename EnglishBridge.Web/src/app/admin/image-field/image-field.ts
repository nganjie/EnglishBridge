import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { AdminContentService } from '../services/admin-content-service';

/**
 * Image d'un élément, d'un mini-cours ou d'un exercice (spec images-cours-exercices) : lien Wikimedia collé
 * ou image envoyée depuis l'ordinateur, crédit (obligatoire pour Wikimedia) et aperçu.
 */
@Component({
  selector: 'app-image-field',
  standalone: false,
  templateUrl: './image-field.html',
  styleUrl: './image-field.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageField {
  private readonly content = inject(AdminContentService);
  private readonly destroyRef = inject(DestroyRef);

  readonly url = input.required<FormControl<string>>();
  readonly credit = input.required<FormControl<string>>();
  /** Texte de remplacement de l'aperçu. */
  readonly alt = input('');
  readonly urlError = input<string | null>(null);
  readonly creditError = input<string | null>(null);
  /** Préfixe des identifiants des champs, unique dans la page. */
  readonly idPrefix = input('image');

  protected readonly uploading = signal(false);
  protected readonly uploadError = signal<string | null>(null);
  /** Valeurs des champs suivies en signaux : le formulaire parent peut les changer (ouverture, réinitialisation). */
  protected readonly value = signal('');
  protected readonly creditValue = signal('');

  constructor() {
    this.follow(this.url, this.value);
    this.follow(this.credit, this.creditValue);
  }

  protected upload(event: Event): void {
    const picker = event.target as HTMLInputElement;
    const file = picker.files?.[0];
    picker.value = '';
    if (!file) {
      return;
    }

    this.uploading.set(true);
    this.uploadError.set(null);
    this.content
      .uploadImage(file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (url) => {
          this.uploading.set(false);
          this.url().setValue(url);
          this.url().markAsDirty();
        },
        error: (error: unknown) => {
          this.uploading.set(false);
          this.uploadError.set(errorMessage(ApiError.from(error).code));
        },
      });
  }

  private follow(control: () => FormControl<string>, target: ReturnType<typeof signal<string>>): void {
    effect((onCleanup) => {
      const current = control();
      target.set(current.value.trim());
      const subscription = current.valueChanges.subscribe((v) => target.set(v.trim()));
      onCleanup(() => subscription.unsubscribe());
    });
  }

  protected remove(): void {
    this.url().setValue('');
    this.credit().setValue('');
    this.url().markAsDirty();
  }
}
