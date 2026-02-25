import { Routes } from '@angular/router';

export const observatoryRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index/index').then((m) => m.ObservatoryIndex),
  },
];
