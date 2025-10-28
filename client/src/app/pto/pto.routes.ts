import { Routes } from '@angular/router';

export const ptoRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index/index').then((m) => m.Index),
  },
  {
    path: 'calendar',
    loadComponent: () => import('./views/calendar/calendar').then((m) => m.Calendar),
  },
];
