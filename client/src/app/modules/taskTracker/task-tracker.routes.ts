import { Route, Routes, UrlMatchResult, UrlSegment } from '@angular/router';

const projectRouteMatcher = (segments: UrlSegment[]): UrlMatchResult | null => {
  if (segments[0]?.path !== 'projects') {
    return null;
  }
  if (segments.length === 2) {
    return {
      consumed: segments,
      posParams: {
        projectId: segments[1],
      },
    };
  }
  if (segments.length === 4 && segments[2]?.path === 'tasks') {
    return {
      consumed: segments,
      posParams: {
        projectId: segments[1],
        taskId: segments[3],
      },
    };
  }
  return null;
};

const projectRoute: Route = {
  matcher: projectRouteMatcher,
  loadComponent: () => import('./views/project/project').then((m) => m.ProjectView),
};

export const taskTrackerRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./views/layout/layout').then((m) => m.TaskTrackerLayout),
    children: [
      {
        path: 'tasks/:taskId',
        loadComponent: () => import('./views/index/index').then((m) => m.Index),
      },
      {
        path: 'my-team',
        loadComponent: () => import('./views/my-team/my-team').then((m) => m.MyTeamView),
      },
      projectRoute,
      {
        path: 'templates',
        loadComponent: () => import('./views/templates/templates').then((m) => m.TemplatesView),
      },
      {
        path: '',
        loadComponent: () => import('./views/index/index').then((m) => m.Index),
      },
    ],
  },
];
