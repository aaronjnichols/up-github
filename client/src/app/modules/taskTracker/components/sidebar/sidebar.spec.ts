import { BreakpointObserver } from '@angular/cdk/layout';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { TaskTrackerSidebar } from './sidebar';

describe('TaskTrackerSidebar', () => {
  let component: TaskTrackerSidebar;
  let fixture: ComponentFixture<TaskTrackerSidebar>;

  const projects = signal([
    {
      completedTaskCount: 0,
      createdBy: 'u1',
      createdUtc: 0,
      currentUserRole: 'Admin' as const,
      id: 1,
      isArchived: false,
      members: [],
      name: 'Alpha',
      tags: [],
      taskCount: 2,
    },
    {
      completedTaskCount: 0,
      createdBy: 'u1',
      createdUtc: 0,
      currentUserRole: 'Admin' as const,
      id: 2,
      isArchived: false,
      members: [],
      name: 'Beta',
      tags: [],
      taskCount: 1,
    },
    {
      completedTaskCount: 0,
      createdBy: 'u1',
      createdUtc: 0,
      currentUserRole: 'Admin' as const,
      id: 3,
      isArchived: true,
      members: [],
      name: 'Gamma',
      tags: [],
      taskCount: 3,
    },
  ]);

  const myTasks = signal([
    {
      assignees: [],
      createdBy: 'u1',
      createdUtc: 0,
      id: 10,
      owner: { displayName: 'User 1', email: 'u1@example.com', id: 'u1' },
      priority: 'Medium' as const,
      projectId: 1,
      status: 'To Do',
      tags: [],
      title: 'Task A',
    },
    {
      assignees: [],
      createdBy: 'u1',
      createdUtc: 0,
      id: 11,
      owner: { displayName: 'User 1', email: 'u1@example.com', id: 'u1' },
      priority: 'Medium' as const,
      projectId: 3,
      status: 'To Do',
      tags: [],
      title: 'Task B',
    },
  ]);

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskTrackerSidebar],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: BreakpointObserver,
          useValue: {
            observe: vi.fn(() => of({ breakpoints: {}, matches: false })),
          },
        },
        {
          provide: Router,
          useValue: {
            navigate: vi.fn(),
            url: '/task-tracker',
          },
        },
        {
          provide: TaskTrackerStore,
          useValue: {
            hasTeamMembers: signal(true),
            loadMyProjects: vi.fn(),
            loadingProjects: signal(false),
            archivedProjects: signal([projects()[2]]),
            activeProjects: signal(projects().slice(0, 2)),
            myTasks,
            myTasksCount: signal(2),
            myTeamBadgeLoaded: signal(true),
            myTeamTasksCount: signal(0),
            projectSidebarCollapsed: signal(false),
            projects,
            resetMyTeamFiltersAndReload: vi.fn(),
            selectMyTasks: vi.fn(),
            selectMyTeam: vi.fn(),
            selectedProjectId: signal<number | null>(null),
          },
        },
      ],
    })
      .overrideComponent(TaskTrackerSidebar, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(TaskTrackerSidebar);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should show all projects when project filter is empty', () => {
    const filteredProjects = (
      component as unknown as { filteredProjects: () => { id: number }[] }
    ).filteredProjects();

    expect(filteredProjects.map((project) => project.id)).toEqual([1, 2]);
  });

  it('should filter projects by name when project filter has text', () => {
    (component as unknown as { projectFilter: { set: (v: string) => void } }).projectFilter.set(
      'be',
    );
    fixture.detectChanges();

    const filteredProjects = (
      component as unknown as { filteredProjects: () => { id: number }[] }
    ).filteredProjects();

    expect(filteredProjects.map((project) => project.id)).toEqual([2]);
  });

  it('should use the shared store collapse state', () => {
    const collapsed = (
      TestBed.inject(TaskTrackerStore) as unknown as {
        projectSidebarCollapsed: ReturnType<typeof signal<boolean>>;
      }
    ).projectSidebarCollapsed;

    collapsed.set(true);
    fixture.detectChanges();

    expect((component as unknown as { collapsed: () => boolean }).collapsed()).toBe(true);
  });
});
