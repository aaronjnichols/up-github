import { Routes } from '@angular/router';
import { IFrameRenderer } from './components/iframe-renderer/iframe-renderer';

export const routes: Routes = [
  {
    path: 'demo',
    loadComponent: () => import('./demo/views').then((m) => m.default),
  },
  {
    path: 'feedback',
    loadComponent: () => import('./feedback/views/index').then((m) => m.FeedbackView),
  },
  {
    path: 'new-projects',
    loadComponent: () => import('./newProjects/views/index/index').then((m) => m.default),
  },
  {
    path: 'pto',
    loadChildren: () => import('./pto/pto.routes').then((m) => m.ptoRoutes),
  },
  { path: 'agent', component: IFrameRenderer },
  { path: 'argos', component: IFrameRenderer },
  { path: 'cert', component: IFrameRenderer },
  { path: 'change', component: IFrameRenderer },
  { path: 'em', component: IFrameRenderer },
  { path: 'empdir', component: IFrameRenderer },
  { path: 'forecast', component: IFrameRenderer },
  { path: 'locator', component: IFrameRenderer },
  { path: 'mapper', component: IFrameRenderer },
  { path: 'pto2', component: IFrameRenderer },
  { path: 'purchases', component: IFrameRenderer },
  { path: 'review', component: IFrameRenderer },
  { path: 'summary', component: IFrameRenderer },
  { path: 'timesheet', component: IFrameRenderer },
  { path: 'vendors', component: IFrameRenderer },
  { path: 'vision', component: IFrameRenderer },
];
