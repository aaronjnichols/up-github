import { Routes } from '@angular/router';

export const titleResearchRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'new',
  },
  {
    path: 'new',
    loadComponent: () => import('./views/index').then((m) => m.TitleResearchIndex),
  },
  {
    path: 'history',
    loadComponent: () => import('./views/index').then((m) => m.TitleResearchIndex),
  },
  {
    path: 'requests/:requestId',
    loadComponent: () => import('./views/index').then((m) => m.TitleResearchIndex),
  },
  {
    path: 'admin',
    loadComponent: () => import('./views/admin').then((m) => m.TitleResearchAdmin),
  },
];
