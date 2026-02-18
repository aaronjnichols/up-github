import { Routes } from '@angular/router';

export const dueDiligenceRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index').then((m) => m.DueDiligenceIndex),
  },
  {
    path: 'admin',
    loadComponent: () => import('./views/admin').then((m) => m.DueDiligenceAdmin),
  },
];
