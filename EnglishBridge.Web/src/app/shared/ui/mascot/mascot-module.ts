import { NgModule } from '@angular/core';
import { Mascot } from './mascot';

/**
 * La mascotte a son propre module : la structure de l'application (chargée au démarrage)
 * l'utilise sans importer tout SharedModule. SharedModule le réexporte.
 */
@NgModule({ declarations: [Mascot], exports: [Mascot] })
export class MascotModule {}
