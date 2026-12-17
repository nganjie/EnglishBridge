import { provideHttpClient, withFetch } from '@angular/common/http';
import { NgModule, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { provideLucideIcons } from '@lucide/angular';
import { App } from './app';
import { AppRoutingModule } from './app-routing-module';
import { LayoutModule } from './layout/layout-module';
import { NAMED_ICONS } from './shared/icons';

@NgModule({
  declarations: [App],
  imports: [BrowserModule, AppRoutingModule, LayoutModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(withFetch()),
    provideLucideIcons(...NAMED_ICONS),
  ],
  bootstrap: [App],
})
export class AppModule {}
