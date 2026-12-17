import { Routes } from '@angular/router';

// Vitrine du système de design, développement seulement (voir design-routes.ts).
export const DESIGN_ROUTES: Routes = [{ path: 'design', loadChildren: () => import('./design-module').then((m) => m.DesignModule) }];
