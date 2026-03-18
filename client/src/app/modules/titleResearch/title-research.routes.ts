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
    path: 'requests/:requestId/review/:requestSetId/files/:fileId',
    loadComponent: () => import('./views/review').then((m) => m.TitleResearchReview),
  },
  {
    path: 'admin/requests/:requestId',
    loadComponent: () => import('./views/admin').then((m) => m.TitleResearchAdmin),
  },
  {
    path: 'admin',
    loadComponent: () => import('./views/admin').then((m) => m.TitleResearchAdmin),
  },
];
