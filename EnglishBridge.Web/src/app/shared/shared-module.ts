import { DialogModule } from '@angular/cdk/dialog';
import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import {
  LucideArrowRightLeft,
  LucideBan,
  LucideBookOpen,
  LucideCheck,
  LucideCheckCheck,
  LucideChevronDown,
  LucideChevronLeft,
  LucideChevronRight,
  LucideChevronUp,
  LucideCircleCheck,
  LucideCircleX,
  LucideExternalLink,
  LucideFileUp,
  LucideFolderTree,
  LucideGripVertical,
  LucideHistory,
  LucideInbox,
  LucideList,
  LucideLoaderCircle,
  LucidePencil,
  LucidePlus,
  LucideRefreshCw,
  LucideSearch,
  LucideTrash2,
  LucideTriangleAlert,
  LucideUpload,
  LucideX,
} from '@lucide/angular';
import { ConfirmDialog } from './ui/confirm-dialog/confirm-dialog';
import { LessonPreview } from './ui/lesson-preview/lesson-preview';
import { Paginator } from './ui/paginator/paginator';
import { StatusBadge } from './ui/status-badge/status-badge';

// Icônes Lucide utilisées par l'application : chaque nouvelle icône est ajoutée ici.
const ICONS = [
  LucideArrowRightLeft,
  LucideBan,
  LucideBookOpen,
  LucideCheck,
  LucideCheckCheck,
  LucideChevronDown,
  LucideChevronLeft,
  LucideChevronRight,
  LucideChevronUp,
  LucideCircleCheck,
  LucideCircleX,
  LucideExternalLink,
  LucideFileUp,
  LucideFolderTree,
  LucideGripVertical,
  LucideHistory,
  LucideInbox,
  LucideList,
  LucideLoaderCircle,
  LucidePencil,
  LucidePlus,
  LucideRefreshCw,
  LucideSearch,
  LucideTrash2,
  LucideTriangleAlert,
  LucideUpload,
  LucideX,
];

const UI = [ConfirmDialog, LessonPreview, Paginator, StatusBadge];

/**
 * Briques réutilisables (shared/ui), modules Angular courants et icônes.
 * Importé par chaque module de fonctionnalité ; ne fournit aucun service.
 */
@NgModule({
  declarations: [...UI],
  imports: [CommonModule, FormsModule, ReactiveFormsModule, RouterModule, DialogModule, ...ICONS],
  exports: [CommonModule, FormsModule, ReactiveFormsModule, RouterModule, ...ICONS, ...UI],
})
export class SharedModule {}
