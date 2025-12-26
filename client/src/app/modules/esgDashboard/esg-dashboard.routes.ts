import { Routes } from '@angular/router';

export const esgDashboardRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index').then((m) => m.EsgDashboardIndex),
  },
  {
    path: 'admin',
    loadComponent: () => import('./views/admin').then((m) => m.EsgDashboardAdminView),
  },
];
