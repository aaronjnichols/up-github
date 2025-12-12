import { Routes } from '@angular/router';

export const projectReviewRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index').then((m) => m.ProjectReviewIndex),
  },
];
