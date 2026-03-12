import { UrlSegment, UrlSegmentGroup } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { taskTrackerRoutes } from './task-tracker.routes';

describe('taskTrackerRoutes', () => {
  it('should include a matcher route for project and task deep links', () => {
    const children = taskTrackerRoutes[0]?.children ?? [];
    const projectRoute = children.find((route) => typeof route.matcher === 'function');
    const group = new UrlSegmentGroup([], {});

    expect(projectRoute).toBeDefined();
    expect(typeof projectRoute?.loadComponent).toBe('function');
    expect(
      projectRoute?.matcher?.(
        [new UrlSegment('projects', {}), new UrlSegment('5', {})],
        group,
        projectRoute!,
      ),
    ).toBeTruthy();
    expect(
      projectRoute?.matcher?.(
        [
          new UrlSegment('projects', {}),
          new UrlSegment('5', {}),
          new UrlSegment('tasks', {}),
          new UrlSegment('18', {}),
        ],
        group,
        projectRoute!,
      ),
    ).toBeTruthy();
  });
});
