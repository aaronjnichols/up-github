import { Routes } from '@angular/router';

export const documentProcessorRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/index/index').then((m) => m.DocumentProcessorIndex),
  },
  {
    path: 'admin',
    loadComponent: () => import('./views/admin/admin').then((m) => m.DocumentProcessorAdmin),
  },
  {
    path: 'group/:code',
    loadComponent: () =>
      import('./views/group-detail/group-detail').then((m) => m.DocumentProcessorGroupDetail),
  },
];
