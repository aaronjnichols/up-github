import { Routes } from '@angular/router';

export const taskTrackerRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/layout/layout').then((m) => m.TaskTrackerLayout),
    children: [
      {
        path: '',
        loadComponent: () => import('./views/index/index').then((m) => m.Index),
      },
      {
        path: 'projects/:projectId',
        loadComponent: () => import('./views/project/project').then((m) => m.ProjectView),
      },
      {
        path: 'templates',
        loadComponent: () => import('./views/templates/templates').then((m) => m.TemplatesView),
      },
    ],
  },
];
