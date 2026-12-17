import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-admin-layout',
  standalone: false,
  templateUrl: './admin-layout.html',
  styleUrl: './admin-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminLayout {
  protected readonly links = [
    { path: 'organisation', label: 'Organisation', icon: 'tree' },
    { path: 'items', label: 'Éléments', icon: 'list' },
    { path: 'lessons', label: 'Mini-cours', icon: 'book' },
    { path: 'import', label: 'Import', icon: 'upload' },
    { path: 'audit-log', label: 'Journal', icon: 'history' },
  ] as const;
}
