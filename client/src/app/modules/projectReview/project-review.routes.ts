import { Routes } from '@angular/router';

export const projectReviewRoutes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('app/modules/projectReview/views/index').then((m) => m.ProjectReviewIndex),
    children: [
      {
        path: '',
        redirectTo: 'outstanding-ar',
        pathMatch: 'full',
      },
      {
        path: 'ar-aging',
        loadComponent: () => import('./views/ar-aging/ar-aging').then((m) => m.ARAgingView),
      },
      {
        path: 'ar-collections',
        loadComponent: () =>
          import('./views/ar-collections/ar-collections').then((m) => m.ARCollectionsView),
      },
      {
        path: 'chargeability',
        loadComponent: () =>
          import('./views/chargeability/chargeability').then((m) => m.ChargeabilityView),
      },
      {
        path: 'outstanding-ar',
        loadComponent: () =>
          import('./views/outstanding-ar-alerts/outstanding-ar-alerts').then(
            (m) => m.OutstandingARAlertsView,
          ),
      },
      {
        path: 'projects',
        loadComponent: () => import('./views/projects/projects').then((m) => m.ProjectsView),
      },
    ],
  },
];
