import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { Project, TeamTask } from '../../viewmodels/task';
import { MyTeamView } from './my-team';

describe('MyTeamView', () => {
  let component: MyTeamView;
  let fixture: ComponentFixture<MyTeamView>;
  let teamMembers: ReturnType<
    typeof signal<{ id: string; name: string; email: string; role: string }[]>
  >;
  let teamTasks: ReturnType<typeof signal<TeamTask[]>>;
  let projects: ReturnType<typeof signal<Project[]>>;
  let selectedAssignees: ReturnType<typeof signal<Set<string>>>;

  const createTask = (assigneeEmail: string) =>
    ({
      assignees: [
        {
          createdUtc: 0,
          id: 1,
          user: {
            displayName: 'Alex Nichols',
            email: assigneeEmail,
            id: 'user-1',
          },
        },
      ],
      createdBy: 'user-1',
      createdUtc: 0,
      id: 1,
      owner: {
        displayName: 'Alex Nichols',
        email: 'anichols@atwell.com',
        id: 'owner-1',
      },
      priority: 'Medium',
      status: 'To Do',
      tags: [],
      title: 'Task 1',
    }) satisfies TeamTask;

  beforeEach(async () => {
    teamMembers = signal([]);
    teamTasks = signal<TeamTask[]>([createTask('anichols@atwell.com')]);
    projects = signal<Project[]>([]);
    selectedAssignees = signal(new Set<string>());

    await TestBed.configureTestingModule({
      imports: [MyTeamView],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: Router,
          useValue: {
            navigate: vi.fn(),
          },
        },
        {
          provide: TaskTrackerStore,
          useValue: {
            clearMyTeamAssigneeFilter: vi.fn(),
            completeTask: vi.fn(() => of(void 0)),
            createTask: vi.fn(() => of({})),
            currentStatuses: signal([]),
            deleteTask: vi.fn(() => of(void 0)),
            hasTeamMembers: signal(true),
            hierarchyLoaded: signal(true),
            loadMyTeamTasks: vi.fn(),
            loadingTasks: signal(false),
            myTeamHideCompleted: signal(true),
            myTeamSelectedAssigneeEmails: selectedAssignees,
            myTeamTaskFilter: signal(''),
            projectStatuses: signal(new Map()),
            projects,
            resetTeamColumns: vi.fn(() => of({ columns: [] })),
            saveTeamColumns: vi.fn(() => of({ columns: [] })),
            selectedProjectId: signal<number | null>(null),
            selectMyTeam: vi.fn(),
            teamColumns: signal([]),
            teamMembers,
            teamTasks,
            toggleMyTeamAssigneeFilter: vi.fn(),
            uncompleteTask: vi.fn(() => of(void 0)),
            updateTask: vi.fn(() => of({})),
            userSettings: signal({
              subTasksEnabled: true,
              hideSubTasksInBoard: false,
            }),
            visibleColumns: signal([]),
          },
        },
      ],
    });

    TestBed.overrideComponent(MyTeamView, {
      set: {
        template: '<div></div>',
      },
    });

    await TestBed.compileComponents();

    fixture = TestBed.createComponent(MyTeamView);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should filter my team tasks when selected email has different domain', () => {
    selectedAssignees.set(new Set(['anichols@atwell-group.com']));
    fixture.detectChanges();

    const filteredTasks = (
      component as unknown as { filteredTasks: () => TeamTask[] }
    ).filteredTasks();

    expect(filteredTasks).toHaveLength(1);
    expect(filteredTasks[0].id).toBe(1);
  });

  it('should filter my team tasks when selected email casing differs', () => {
    selectedAssignees.set(new Set(['ANICHOLS@ATWELL-GROUP.COM']));
    fixture.detectChanges();

    const filteredTasks = (
      component as unknown as { filteredTasks: () => TeamTask[] }
    ).filteredTasks();

    expect(filteredTasks).toHaveLength(1);
    expect(filteredTasks[0].id).toBe(1);
  });

  it('should include assignee options derived from team tasks', () => {
    fixture.detectChanges();

    const assigneeOptions = (
      component as unknown as { myTeamAssigneeOptions: () => { email: string; name: string }[] }
    ).myTeamAssigneeOptions();

    expect(assigneeOptions.some((o) => o.email === 'anichols@atwell.com')).toBe(true);
  });

  it('should dedupe assignee options by normalized email key', () => {
    teamMembers.set([
      {
        id: 'member-1',
        name: 'Alex Nichols',
        email: 'anichols@atwell-group.com',
        role: 'Team Member',
      },
    ]);
    fixture.detectChanges();

    const assigneeOptions = (
      component as unknown as { myTeamAssigneeOptions: () => { email: string; name: string }[] }
    ).myTeamAssigneeOptions();

    expect(assigneeOptions.filter((o) => o.name === 'Alex Nichols')).toHaveLength(1);
    expect(assigneeOptions[0].email).toBe('anichols@atwell-group.com');
  });

  it('should build project-scoped assignee options from project members', () => {
    projects.set([
      {
        id: 15,
        name: 'Project A',
        createdUtc: 0,
        createdBy: 'owner-1',
        currentUserRole: 'Admin',
        taskCount: 0,
        completedTaskCount: 0,
        subTasksEnabled: true,
        subTaskAssigneesEnabled: true,
        members: [
          {
            id: 1,
            role: 'User',
            createdUtc: 0,
            user: {
              id: 'member-1',
              email: 'projectmember@atwell.com',
              displayName: 'Project Member',
            },
          },
        ],
        tags: [],
      },
    ]);
    fixture.detectChanges();

    const projectAssigneeOptions = (
      component as unknown as {
        myTeamProjectAssigneeOptions: () => Map<
          number,
          { id: string; email: string; displayName: string }[]
        >;
      }
    ).myTeamProjectAssigneeOptions();

    expect(projectAssigneeOptions.get(15)).toEqual([
      {
        id: 'member-1',
        email: 'projectmember@atwell.com',
        displayName: 'Project Member',
        photoUrl: undefined,
      },
    ]);
  });
});
