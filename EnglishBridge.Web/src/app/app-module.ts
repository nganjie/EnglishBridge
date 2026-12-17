import { provideHttpClient, withFetch } from '@angular/common/http';
import { NgModule, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { LucideSettings, provideLucideIcons } from '@lucide/angular';
import { App } from './app';
import { AppRoutingModule } from './app-routing-module';
import { NAMED_ICONS } from './shared/icons';

@NgModule({
  declarations: [App],
  imports: [BrowserModule, AppRoutingModule, LucideSettings],
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(withFetch()),
    provideLucideIcons(...NAMED_ICONS),
  ],
  bootstrap: [App],
})
export class AppModule {}
