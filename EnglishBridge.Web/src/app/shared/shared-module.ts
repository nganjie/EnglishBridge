import { DialogModule } from '@angular/cdk/dialog';
import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { LucideDynamicIcon } from '@lucide/angular';
import { ICONS, provideNamedIcons } from './icons';
import { AvatarModule } from './ui/avatar/avatar-module';
import { EmptyState } from './ui/empty-state/empty-state';
import { ErrorState } from './ui/error-state/error-state';
import { IconTile } from './ui/icon-tile/icon-tile';
import { MascotModule } from './ui/mascot/mascot-module';
import { PageHeader } from './ui/page-header/page-header';
import { ProgressRing } from './ui/progress-ring/progress-ring';
import { Skeleton } from './ui/skeleton/skeleton';
import { StatCard } from './ui/stat-card/stat-card';
import { ItemImage } from './ui/item-image/item-image';
import { StateChip } from './ui/state-chip/state-chip';
import { ConfirmDialog } from './ui/confirm-dialog/confirm-dialog';
import { LessonCheck } from './ui/lesson-check/lesson-check';
import { LessonPreview } from './ui/lesson-preview/lesson-preview';
import { ListenButtons } from './ui/listen-buttons/listen-buttons';
import { Paginator } from './ui/paginator/paginator';
import { Question } from './ui/question/question';
import { ProduceCard } from './ui/review-card/produce-card';
import { RatingButtons } from './ui/review-card/rating-buttons';
import { RecognizeCard } from './ui/review-card/recognize-card';
import { SpeakCard } from './ui/review-card/speak-card';
import { StatusBadge } from './ui/status-badge/status-badge';

const UI = [
  ConfirmDialog,
  EmptyState,
  ErrorState,
  IconTile,
  LessonCheck,
  LessonPreview,
  ListenButtons,
  PageHeader,
  Paginator,
  ProduceCard,
  ProgressRing,
  Question,
  RatingButtons,
  RecognizeCard,
  SpeakCard,
  Skeleton,
  StatCard,
  StateChip,
  ItemImage,
  StatusBadge,
];

/**
 * Briques réutilisables (shared/ui), modules Angular courants et icônes.
 * Importé par chaque module de fonctionnalité ; ne fournit aucun service, seulement le registre
 * des icônes nommées.
 */
@NgModule({
  declarations: [...UI],
  imports: [CommonModule, FormsModule, ReactiveFormsModule, RouterModule, DialogModule, LucideDynamicIcon, MascotModule, AvatarModule, ...ICONS],
  providers: [provideNamedIcons()],
  exports: [CommonModule, FormsModule, ReactiveFormsModule, RouterModule, LucideDynamicIcon, MascotModule, AvatarModule, ...ICONS, ...UI],
})
export class SharedModule {}
