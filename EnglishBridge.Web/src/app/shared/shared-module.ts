import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { LucideCircleCheck, LucideCircleX, LucideLoaderCircle, LucideRefreshCw } from '@lucide/angular';

// Icônes Lucide utilisées par l'application : chaque nouvelle icône est ajoutée ici.
const ICONS = [LucideCircleCheck, LucideCircleX, LucideLoaderCircle, LucideRefreshCw];

/**
 * Briques réutilisables (shared/ui), modules Angular courants et icônes.
 * Importé par chaque module de fonctionnalité ; ne fournit aucun service.
 */
@NgModule({
  declarations: [],
  imports: [CommonModule, ReactiveFormsModule, ...ICONS],
  exports: [CommonModule, ReactiveFormsModule, ...ICONS],
})
export class SharedModule {}
