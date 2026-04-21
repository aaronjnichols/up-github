import { Routes } from '@angular/router';
import { IFrameRenderer } from 'app/components/iframe-renderer/iframe-renderer';
import { UnsupportedBrowserView } from './components/unsupported-browser';

export const routes: Routes = [
  { path: 'adp', component: IFrameRenderer },
  { path: 'advisor', component: IFrameRenderer },
  { path: 'agc', component: IFrameRenderer },
  { path: 'agent', component: IFrameRenderer },
  { path: 'argos', component: IFrameRenderer },
  { path: 'brandfolder', component: IFrameRenderer },
  { path: 'cert', component: IFrameRenderer },
  { path: 'change', component: IFrameRenderer },
  { path: 'concur', component: IFrameRenderer },
  {
    path: '',
    redirectTo: 'home',
    pathMatch: 'full',
  },
  {
    path: 'home',
    loadComponent: () => import('./home/views/index').then((m) => m.HomeIndex),
  },
  {
    path: 'demo',
    loadComponent: () => import('./modules/demo/views').then((m) => m.default),
  },
  {
    path: 'document-processor',
    loadChildren: () =>
      import('app/modules/documentProcessor/document-processor.routes').then(
        (m) => m.documentProcessorRoutes,
      ),
  },
  {
    path: 'due-diligence',
    loadChildren: () =>
      import('app/modules/dueDiligence/due-diligence.routes').then((m) => m.dueDiligenceRoutes),
  },
  { path: 'em', component: IFrameRenderer },
  { path: 'empdir', component: IFrameRenderer },
  {
    path: 'corporate-sustainability-dashboard',
    loadChildren: () =>
      import('app/modules/esgDashboard/esg-dashboard.routes').then((m) => m.esgDashboardRoutes),
  },
  {
    path: 'esg-dashboard/admin',
    redirectTo: 'corporate-sustainability-dashboard/admin',
    pathMatch: 'full',
  },
  {
    path: 'esg-dashboard',
    redirectTo: 'corporate-sustainability-dashboard',
    pathMatch: 'full',
  },
  {
    path: 'feedback',
    loadComponent: () => import('app/modules/feedback/views/index').then((m) => m.FeedbackView),
  },
  { path: 'forecast', component: IFrameRenderer },
  { path: 'greenhouse', component: IFrameRenderer },
  { path: 'lms', component: IFrameRenderer },
  { path: 'locator', component: IFrameRenderer },
  { path: 'mapper', component: IFrameRenderer },

  {
    path: 'navigation-routes',
    loadChildren: () =>
      import('app/modules/navigation-routes/navigation-routes.routes').then(
        (m) => m.navigationRoutesRoutes,
      ),
  },
  {
    path: 'notifications',
    loadChildren: () =>
      import('app/modules/notifications/notifications.routes').then((m) => m.notificationRoutes),
  },
  {
    path: 'new-projects',
    loadComponent: () => import('app/modules/newProjects/views/index/index').then((m) => m.default),
  },
  {
    path: 'observatory',
    loadChildren: () =>
      import('app/modules/observatory/observatory.routes').then((m) => m.observatoryRoutes),
  },
  { path: 'pinnacle-series', component: IFrameRenderer },
  {
    path: 'project-folder-creator',
    loadChildren: () =>
      import('app/modules/projectFolderCreator/project-folder-creator.routes').then(
        (m) => m.projectFolderCreatorRoutes,
      ),
  },
  {
    path: 'project-locator',
    loadChildren: () =>
      import('app/modules/projectLocator/project-locator.routes').then(
        (m) => m.projectLocatorRoutes,
      ),
  },
  {
    path: 'project-review',
    loadChildren: () =>
      import('app/modules/projectReview/project-review.routes').then((m) => m.projectReviewRoutes),
  },
  {
    path: 'pto',
    loadChildren: () => import('app/modules/pto/pto.routes').then((m) => m.ptoRoutes),
  },
  {
    path: 'software-deployment',
    loadChildren: () =>
      import('app/modules/software-deployment/software-deployment.routes').then(
        (m) => m.softwareDeploymentRoutes,
      ),
  },
  {
    path: 'support',
    loadChildren: () => import('app/modules/support/support.routes').then((m) => m.supportRoutes),
  },
  {
    path: 'task-tracker',
    loadChildren: () =>
      import('app/modules/taskTracker/task-tracker.routes').then((m) => m.taskTrackerRoutes),
  },
  {
    path: 'title-research',
    loadChildren: () =>
      import('app/modules/titleResearch/title-research.routes').then((m) => m.titleResearchRoutes),
  },
  {
    path: 'whiteboard',
    loadChildren: () =>
      import('app/modules/whiteboard/whiteboard.routes').then((m) => m.whiteboardRoutes),
  },
  { path: 'pto-dashboard', component: IFrameRenderer },
  { path: 'purchases', component: IFrameRenderer },
  { path: 'review', component: IFrameRenderer },
  { path: 'rvi-intranet', component: IFrameRenderer },
  {
    path: 'roles',
    loadChildren: () => import('app/modules/roles/roles.routes').then((m) => m.rolesRoutes),
  },
  { path: 'sharefile', component: IFrameRenderer },
  { path: 'summary', component: IFrameRenderer },
  { path: 'timesheet', component: IFrameRenderer },
  { path: 'unsupported-browser', component: UnsupportedBrowserView },
  { path: 'vendors', component: IFrameRenderer },
  { path: 'vision', component: IFrameRenderer },
];
