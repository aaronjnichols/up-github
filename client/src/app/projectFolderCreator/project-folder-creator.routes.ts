import { Routes } from '@angular/router';

export const projectFolderCreatorRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index').then((m) => m.ProjectFolderCreatorIndex),
  },
  {
    path: 'admin',
    loadComponent: () => import('./views/admin').then((m) => m.ProjectFolderCreatorAdmin),
  },
];
