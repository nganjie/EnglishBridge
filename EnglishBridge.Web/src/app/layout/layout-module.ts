import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { LucideDynamicIcon, LucideMonitor, LucideMoon, LucideSun } from '@lucide/angular';
import { provideNamedIcons } from '../shared/icons';
import { AvatarModule } from '../shared/ui/avatar/avatar-module';
import { MascotModule } from '../shared/ui/mascot/mascot-module';
import { Nav } from './nav/nav';
import { Preferences } from './preferences/preferences';
import { Shell } from './shell/shell';

/**
 * Structure de l'espace apprenant (menu, en-tête, barre d'onglets). Importé par AppModule :
 * il n'importe pas SharedModule, pour garder le bundle de démarrage léger.
 */
@NgModule({
  declarations: [Shell, Nav, Preferences],
  imports: [RouterModule, MascotModule, AvatarModule, LucideDynamicIcon, LucideSun, LucideMoon, LucideMonitor],
  providers: [provideNamedIcons()],
  exports: [Shell, Preferences],
})
export class LayoutModule {}
