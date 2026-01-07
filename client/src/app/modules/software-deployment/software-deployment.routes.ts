import { Routes } from '@angular/router';

export const softwareDeploymentRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index/index').then((m) => m.DeploymentIndexView),
  },
];
