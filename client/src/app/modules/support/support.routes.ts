import { Routes } from '@angular/router';

export const supportRoutes: Routes = [
  {
    path: 'admin',
    loadComponent: () =>
      import('./views/admin-dashboard/admin-dashboard').then((m) => m.AdminDashboard),
  },
  {
    path: 'admin/mappings',
    loadComponent: () =>
      import('./views/manage-mappings/manage-mappings').then((m) => m.ManageMappings),
  },
  {
    path: 'article/:slug',
    loadComponent: () => import('./views/index/index').then((m) => m.SupportIndex),
  },
  {
    path: '',
    loadComponent: () => import('./views/index/index').then((m) => m.SupportIndex),
  },
];
