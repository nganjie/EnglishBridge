import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { ReviewCounter } from '../services/review-counter';

@Component({
  selector: 'app-admin-layout',
  standalone: false,
  templateUrl: './admin-layout.html',
  styleUrl: './admin-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminLayout implements OnInit {
  protected readonly pending = inject(ReviewCounter).pending;
  private readonly counter = inject(ReviewCounter);

  protected readonly sections = [
    {
      label: 'Contenu',
      links: [
        { path: 'review', label: 'À valider', icon: 'inbox' },
        { path: 'organisation', label: 'Organisation', icon: 'folder-tree' },
        { path: 'items', label: 'Éléments', icon: 'list' },
        { path: 'lessons', label: 'Mini-cours', icon: 'book-open' },
        { path: 'exercises', label: 'Exercices', icon: 'clipboard-check' },
        { path: 'resources', label: 'Ressources', icon: 'headphones' },
        { path: 'import', label: 'Import', icon: 'upload' },
      ],
    },
    {
      label: 'Suivi',
      links: [
        { path: 'audit-log', label: 'Journal', icon: 'history' },
        { path: 'users', label: 'Comptes', icon: 'users' },
        { path: 'settings', label: 'Réglages', icon: 'settings' },
      ],
    },
  ] as const;

  ngOnInit(): void {
    this.counter.refresh();
  }
}
