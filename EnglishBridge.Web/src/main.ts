import { platformBrowser } from '@angular/platform-browser';
import { AppModule } from './app/app-module';
import { loadRuntimeConfig } from './app/core/runtime-config';

loadRuntimeConfig()
  .then(() => platformBrowser().bootstrapModule(AppModule))
  .catch(err => console.error(err));
