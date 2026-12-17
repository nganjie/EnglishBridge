import { NgModule } from '@angular/core';
import { Avatar } from './avatar';

/** L'avatar a son propre module, comme la mascotte : la structure de l'application l'affiche sans SharedModule. */
@NgModule({ declarations: [Avatar], exports: [Avatar] })
export class AvatarModule {}
