import { Routes } from '@angular/router';

export const dueDiligenceRoutes: Routes = [
  {
    path: 'admin',
    loadComponent: () => import('./views/admin').then((m) => m.DueDiligenceAdmin),
  },
  {
    path: '',
    loadComponent: () => import('./views/index').then((m) => m.DueDiligenceIndex),
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'new',
      },
      {
        path: 'new',
        loadComponent: () =>
          import('./views/new-request').then((m) => m.DueDiligenceNewRequest),
      },
      {
        path: 'history',
        loadComponent: () => import('./views/history').then((m) => m.DueDiligenceHistory),
      },
      {
        path: 'requests/:id',
        loadComponent: () =>
          import('./views/request-detail').then((m) => m.DueDiligenceRequestDetail),
      },
    ],
  },
];
