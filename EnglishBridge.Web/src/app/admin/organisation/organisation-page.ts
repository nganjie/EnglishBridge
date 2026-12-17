import { CdkDragDrop, moveItemInArray } from '@angular/cdk/drag-drop';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { DomainTreeDto, ThemeDto } from '../../core/api/content-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminContentService } from '../services/admin-content-service';

type Editing = { kind: 'domain' | 'theme'; id: string } | null;

/** Domaines et thèmes : ajout, renommage, activation, ordre, déplacement, suppression. */
@Component({
  selector: 'app-organisation-page',
  standalone: false,
  templateUrl: './organisation-page.html',
  styleUrl: './organisation-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrganisationPage implements OnInit {
  private readonly content = inject(AdminContentService);
  private readonly confirmService = inject(ConfirmService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly tree = signal<DomainTreeDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly editing = signal<Editing>(null);
  protected readonly addingThemeTo = signal<string | null>(null);
  protected readonly movingTheme = signal<string | null>(null);
  protected newDomainName = '';
  protected editName = '';
  protected newThemeName = '';

  ngOnInit(): void {
    this.reload();
  }

  protected reload(): void {
    this.content
      .getTree()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tree) => {
          this.tree.set(tree);
          this.loading.set(false);
        },
        error: (e: unknown) => {
          this.loading.set(false);
          this.fail(e);
        },
      });
  }

  protected addDomain(): void {
    const name = this.newDomainName.trim();
    if (name) {
      this.run(this.content.createDomain(name), () => (this.newDomainName = ''));
    }
  }

  protected startEdit(kind: 'domain' | 'theme', id: string, name: string): void {
    this.editing.set({ kind, id });
    this.editName = name;
  }

  protected isEditing(kind: 'domain' | 'theme', id: string): boolean {
    const editing = this.editing();
    return editing?.kind === kind && editing.id === id;
  }

  protected cancelEdit(): void {
    this.editing.set(null);
  }

  protected saveDomain(domain: DomainTreeDto, changes: Partial<Pick<DomainTreeDto, 'name' | 'is_active'>>): void {
    this.run(this.content.updateDomain({ ...domain, ...changes }), () => this.editing.set(null));
  }

  protected saveTheme(theme: ThemeDto, changes: Partial<Pick<ThemeDto, 'name' | 'is_active' | 'domain_id'>>): void {
    this.run(this.content.updateTheme({ ...theme, ...changes }), () => {
      this.editing.set(null);
      this.movingTheme.set(null);
    });
  }

  protected deleteDomain(domain: DomainTreeDto): void {
    this.confirmThen(`Supprimer le domaine « ${domain.name} » ?`, () => this.content.deleteDomain(domain.id));
  }

  protected deleteTheme(theme: ThemeDto): void {
    this.confirmThen(`Supprimer le thème « ${theme.name} » ?`, () => this.content.deleteTheme(theme.id));
  }

  protected startAddTheme(domainId: string): void {
    this.addingThemeTo.set(domainId);
    this.newThemeName = '';
  }

  protected addTheme(domainId: string): void {
    const name = this.newThemeName.trim();
    if (name) {
      this.run(this.content.createTheme(domainId, name), () => this.addingThemeTo.set(null));
    }
  }

  protected moveDomain(from: number, to: number): void {
    const domains = [...this.tree()];
    if (to < 0 || to >= domains.length || from === to) {
      return;
    }

    moveItemInArray(domains, from, to);
    this.tree.set(domains);
    this.run(this.content.reorderDomains(domains.map((d) => d.id)));
  }

  protected moveTheme(domain: DomainTreeDto, from: number, to: number): void {
    const themes = [...domain.themes];
    if (to < 0 || to >= themes.length || from === to) {
      return;
    }

    moveItemInArray(themes, from, to);
    this.tree.update((tree) => tree.map((d) => (d.id === domain.id ? { ...d, themes } : d)));
    this.run(this.content.reorderThemes(domain.id, themes.map((t) => t.id)));
  }

  protected dropDomain(event: CdkDragDrop<DomainTreeDto[]>): void {
    this.moveDomain(event.previousIndex, event.currentIndex);
  }

  protected dropTheme(domain: DomainTreeDto, event: CdkDragDrop<ThemeDto[]>): void {
    this.moveTheme(domain, event.previousIndex, event.currentIndex);
  }

  protected otherDomains(domainId: string): DomainTreeDto[] {
    return this.tree().filter((d) => d.id !== domainId);
  }

  private confirmThen(message: string, action: () => Observable<void>): void {
    this.confirmService
      .confirm({ title: 'Confirmer la suppression', message, confirmLabel: 'Supprimer' })
      .pipe(
        filter(Boolean),
        switchMap(() => action()),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({ next: () => this.done(), error: (e: unknown) => this.fail(e) });
  }

  /** Toute modification recharge l'arborescence : positions, compteurs et versions restent exacts. */
  private run(request: Observable<unknown>, after?: () => void): void {
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        after?.();
        this.done();
      },
      error: (e: unknown) => this.fail(e),
    });
  }

  private done(): void {
    this.error.set(null);
    this.reload();
  }

  private fail(error: unknown): void {
    this.error.set(errorMessage(ApiError.from(error).code));
    this.reload();
  }
}
