import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { ProfilePage } from './profile-page';
import { ReminderSettings } from './reminder-settings';

@NgModule({
  declarations: [ProfilePage, ReminderSettings],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: ProfilePage, title: 'Profil · EnglishBridge' }])],
})
export class ProfileModule {}
