import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { ChatPage } from './chat-page';
import { ScenariosPage } from './scenarios-page';

@NgModule({
  declarations: [ScenariosPage, ChatPage],
  imports: [
    SharedModule,
    RouterModule.forChild([
      { path: '', component: ScenariosPage },
      { path: ':id', component: ChatPage },
    ]),
  ],
})
export class ConversationModule {}
