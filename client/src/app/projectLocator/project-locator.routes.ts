import { Routes } from '@angular/router';

export const projectLocatorRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index').then((m) => m.ProjectLocatorIndex),
  },
  {
    path: 'admin',
    loadComponent: () => import('./views/admin/index').then((m) => m.ProjectLocatorAdminIndex),
  },
  {
    path: ':searchQuery',
    loadComponent: () => import('./views/index').then((m) => m.ProjectLocatorIndex),
  },
];
