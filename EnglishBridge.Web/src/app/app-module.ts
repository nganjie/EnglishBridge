import { HttpClient, provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { NgModule, inject, isDevMode, provideAppInitializer, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { provideServiceWorker } from '@angular/service-worker';
import { environment } from '../environments/environment';
import { App } from './app';
import { AppRoutingModule } from './app-routing-module';
import { authInterceptor } from './core/auth/auth-interceptor';
import { ApiResponse } from './core/api/models';
import { AccentService } from './core/audio/accent-service';
import { AuthService } from './core/auth/auth-service';
import { LayoutModule } from './layout/layout-module';

@NgModule({
  declarations: [App],
  imports: [BrowserModule, AppRoutingModule, LayoutModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(withFetch(), withInterceptors([authInterceptor])),
    // La session (jeton gardé dans le navigateur) est rétablie avant la première navigation et ses gardes.
    provideAppInitializer(() => inject(AuthService).restore()),
    // Accent par défaut de la plateforme, sans retarder le démarrage (spec reglages-plateforme).
    provideAppInitializer(() => {
      const accents = inject(AccentService);
      inject(HttpClient)
        .get<ApiResponse<{ default_accent: string }>>(`${environment.apiBaseUrl}/settings`)
        .subscribe({ next: (response) => accents.applyDefault(response.data?.default_accent), error: () => undefined });
    }),
    // Site installable et notifications de rappel (spec rappels, N1, N2) ; rien n'est gardé hors ligne pour l'API.
    provideServiceWorker('ngsw-worker.js', { enabled: !isDevMode(), registrationStrategy: 'registerWhenStable:30000' }),
  ],
  bootstrap: [App],
})
export class AppModule {}
