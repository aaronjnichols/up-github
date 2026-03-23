import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { BehaviorSubject, of } from 'rxjs';
import { afterEach, vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { Task } from '../../viewmodels/task';
import { ProjectView } from './project';

describe('ProjectView', () => {
  let component: ProjectView;
  let fixture: ComponentFixture<ProjectView>;
  let router: { navigate: ReturnType<typeof vi.fn> };
  let toastService: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };
  let paramMap$: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let storeMock: {
    createCustomField: ReturnType<typeof vi.fn>;
    createStatus: ReturnType<typeof vi.fn>;
    createTag: ReturnType<typeof vi.fn>;
    createTask: ReturnType<typeof vi.fn>;
    completeTask: ReturnType<typeof vi.fn>;
    currentStatuses: ReturnType<
      typeof signal<
        { id: number; name: string; color: string; sortOrder: number; isSystem: boolean }[]
      >
    >;
    deleteCustomField: ReturnType<typeof vi.fn>;
    deleteProject: ReturnType<typeof vi.fn>;
    deleteStatus: ReturnType<typeof vi.fn>;
    deleteTag: ReturnType<typeof vi.fn>;
    deleteTask: ReturnType<typeof vi.fn>;
    hideCompleted: ReturnType<typeof signal<boolean>>;
    loadProject: ReturnType<typeof vi.fn>;
    loadProjectColumns: ReturnType<typeof vi.fn>;
    loadProjectTasks: ReturnType<typeof vi.fn>;
    loadingTasks: ReturnType<typeof signal<boolean>>;
    projectColumns: ReturnType<typeof signal<Map<number, unknown[]>>>;
    projectSidebarCollapsed: ReturnType<typeof signal<boolean>>;
    projectStatuses: ReturnType<typeof signal<Map<number, unknown[]>>>;
    projects: ReturnType<
      typeof signal<
        {
          id: number;
          name: string;
          description?: string;
          subTasksEnabled: boolean;
          subTaskAssigneesEnabled: boolean;
        }[]
      >
    >;
    reorderStatuses: ReturnType<typeof vi.fn>;
    reorderTasks: ReturnType<typeof vi.fn>;
    resetProjectColumns: ReturnType<typeof vi.fn>;
    saveBoardCardConfig: ReturnType<typeof vi.fn>;
    saveProjectColumns: ReturnType<typeof vi.fn>;
    selectProject: ReturnType<typeof vi.fn>;
    tagError?: unknown;
    taskFilter: ReturnType<typeof signal<string>>;
    tasks: ReturnType<typeof signal<Task[]>>;
    uncompleteTask: ReturnType<typeof vi.fn>;
    updateCustomField: ReturnType<typeof vi.fn>;
    updateMemberRole: ReturnType<typeof vi.fn>;
    updateProject: ReturnType<typeof vi.fn>;
    updateStatus: ReturnType<typeof vi.fn>;
    updateTag: ReturnType<typeof vi.fn>;
    updateTask: ReturnType<typeof vi.fn>;
    updateTaskStatus: ReturnType<typeof vi.fn>;
    updateUserSettings: ReturnType<typeof vi.fn>;
    addCustomFieldOption: ReturnType<typeof vi.fn>;
    addProjectMember: ReturnType<typeof vi.fn>;
    deleteCustomFieldOption: ReturnType<typeof vi.fn>;
    removeProjectMember: ReturnType<typeof vi.fn>;
    userSettings: ReturnType<
      typeof signal<{ subTasksEnabled: boolean; hideSubTasksInBoard: boolean }>
    >;
    visibleColumns: ReturnType<typeof signal<unknown[]>>;
    boardCardConfig: ReturnType<
      typeof signal<Map<number | null, { projectId: number | null; visibleFields: string[] }>>
    >;
  };

  const createTask = (overrides: Partial<Task> = {}): Task => ({
    assignees: [],
    createdBy: 'reviewer@example.com',
    createdUtc: 1739836800000,
    customFieldValues: [],
    id: 7,
    owner: {
      displayName: 'Reviewer',
      email: 'reviewer@example.com',
      id: 'owner-1',
    },
    priority: 'Medium',
    projectId: 42,
    status: 'To Do',
    tags: [],
    title: 'Seed task',
    ...overrides,
  });

  beforeEach(async () => {
    router = {
      navigate: vi.fn(() => Promise.resolve(true)),
    };
    toastService = {
      success: vi.fn(),
      error: vi.fn(),
    };
    paramMap$ = new BehaviorSubject(convertToParamMap({}));
    storeMock = {
      createCustomField: vi.fn(() => of({})),
      createStatus: vi.fn(() => of({})),
      createTag: vi.fn(() => of({})),
      createTask: vi.fn(() => of(createTask({ id: 12 }))),
      completeTask: vi.fn(() => of(createTask({ status: 'Completed' }))),
      currentStatuses: signal([]),
      deleteCustomField: vi.fn(() => of(void 0)),
      deleteProject: vi.fn(() => of(void 0)),
      deleteStatus: vi.fn(() => of(void 0)),
      deleteTag: vi.fn(() => of(void 0)),
      deleteTask: vi.fn(() => of(void 0)),
      hideCompleted: signal(false),
      loadProject: vi.fn(),
      loadProjectColumns: vi.fn(),
      loadProjectTasks: vi.fn(),
      loadingTasks: signal(false),
      projectColumns: signal(new Map()),
      projectSidebarCollapsed: signal(false),
      projectStatuses: signal(new Map()),
      projects: signal([
        {
          description: 'Project description',
          id: 42,
          name: 'Project Alpha',
          subTaskAssigneesEnabled: true,
          subTasksEnabled: true,
        },
      ]),
      reorderStatuses: vi.fn(() => of(void 0)),
      reorderTasks: vi.fn(() => of([])),
      resetProjectColumns: vi.fn(() => of({ columns: [] })),
      saveBoardCardConfig: vi.fn(() => of(void 0)),
      saveProjectColumns: vi.fn(() => of({ columns: [] })),
      selectProject: vi.fn(),
      taskFilter: signal(''),
      tasks: signal<Task[]>([]),
      uncompleteTask: vi.fn(() => of(createTask({ status: 'To Do' }))),
      updateCustomField: vi.fn(() => of({})),
      updateMemberRole: vi.fn(() => of(void 0)),
      updateProject: vi.fn(() => of({})),
      updateStatus: vi.fn(() => of({})),
      updateTag: vi.fn(() => of({})),
      updateTask: vi.fn(() => of(createTask())),
      updateTaskStatus: vi.fn(() => of(createTask({ status: 'Completed' }))),
      updateUserSettings: vi.fn(() => of({ hideSubTasksInBoard: false, subTasksEnabled: true })),
      addCustomFieldOption: vi.fn(() => of({})),
      addProjectMember: vi.fn(() => of(void 0)),
      deleteCustomFieldOption: vi.fn(() => of(void 0)),
      removeProjectMember: vi.fn(() => of(void 0)),
      userSettings: signal({ subTasksEnabled: true, hideSubTasksInBoard: false }),
      visibleColumns: signal([]),
      boardCardConfig: signal(new Map()),
    };

    await TestBed.configureTestingModule({
      imports: [ProjectView],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: TaskTrackerStore,
          useValue: storeMock,
        },
        {
          provide: ActivatedRoute,
          useValue: {
            paramMap: paramMap$.asObservable(),
          },
        },
        {
          provide: Router,
          useValue: router,
        },
        {
          provide: CurrentUserService,
          useValue: {
            getUser: vi.fn(() => of({ name: 'reviewer@example.com' })),
          },
        },
        {
          provide: ToastService,
          useValue: toastService,
        },
      ],
    })
      .overrideComponent(ProjectView, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(ProjectView);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should open the task modal when a valid task deep link is loaded', async () => {
    storeMock.tasks.set([createTask()]);
    paramMap$.next(
      convertToParamMap({
        projectId: '42',
        taskId: '7',
      }),
    );
    fixture.detectChanges();
    await fixture.whenStable();

    expect(component['showTaskModal']()).toBe(true);
    expect(component['editingTask']()?.id).toBe(7);
    expect(storeMock.projectSidebarCollapsed()).toBe(true);
    expect(storeMock.selectProject).toHaveBeenCalledWith(42);
    expect(storeMock.loadProject).toHaveBeenCalledWith(42);
  });

  it('should show an error and navigate back when a task deep link is invalid', async () => {
    paramMap$.next(
      convertToParamMap({
        projectId: '42',
        taskId: '999',
      }),
    );
    fixture.detectChanges();
    await fixture.whenStable();

    expect(toastService.error).toHaveBeenCalledWith(
      'Task Not Found',
      'The requested task does not exist in this project.',
    );
    expect(router.navigate).toHaveBeenCalledWith(['/task-tracker', 'projects', 42], {
      replaceUrl: true,
    });
  });

  it('should navigate back to the project route when opening a new task from a task deep link', () => {
    component['projectId'].set(42);
    component['routeTaskId'].set(7);

    component['onCreateTask']();

    expect(component['routeTaskId']()).toBeNull();
    expect(component['showTaskModal']()).toBe(true);
    expect(router.navigate).toHaveBeenCalledWith(['/task-tracker', 'projects', 42], {
      replaceUrl: false,
    });
  });

  it('should clear the task route when creating a sub-task from a deep link', () => {
    component['projectId'].set(42);
    component['routeTaskId'].set(7);

    component['onCreateSubTask'](15);

    expect(component['routeTaskId']()).toBeNull();
    expect(component['creatingParentTaskId']()).toBe(15);
    expect(component['showTaskModal']()).toBe(true);
    expect(router.navigate).toHaveBeenCalledWith(['/task-tracker', 'projects', 42], {
      replaceUrl: false,
    });
  });

  it('should clear the task route when closing the task modal', () => {
    component['projectId'].set(42);
    component['routeTaskId'].set(7);
    component['showTaskModal'].set(true);
    component['editingTask'].set(createTask());

    component['onCloseTaskModal']();

    expect(component['showTaskModal']()).toBe(false);
    expect(component['editingTask']()).toBeNull();
    expect(component['routeTaskId']()).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/task-tracker', 'projects', 42], {
      replaceUrl: false,
    });
  });

  it('should load project data and columns when opening settings', () => {
    component['projectId'].set(42);

    component['onManageSettings']();

    expect(storeMock.loadProject).toHaveBeenCalledWith(42);
    expect(storeMock.loadProjectColumns).toHaveBeenCalledWith(42);
    expect(component['showSettingsModal']()).toBe(true);
  });

  it('should update task status from board drag and show a success toast', () => {
    vi.useFakeTimers();

    component['onTaskStatusChanged']({
      newIndex: 1,
      newStatus: 'Completed',
      taskId: 7,
    });

    vi.runAllTimers();

    expect(storeMock.updateTaskStatus).toHaveBeenCalledWith(7, 'Completed', 1);
    expect(toastService.success).toHaveBeenCalledWith('Task status updated successfully');
  });

  it('should reorder tasks from the board and show a success toast', () => {
    vi.useFakeTimers();

    component['onTaskReordered']({
      taskOrders: [
        { orderIndex: 0, taskId: 7 },
        { orderIndex: 1, taskId: 8 },
      ],
    });

    vi.runAllTimers();

    expect(storeMock.reorderTasks).toHaveBeenCalledWith([
      { orderIndex: 0, taskId: 7 },
      { orderIndex: 1, taskId: 8 },
    ]);
    expect(toastService.success).toHaveBeenCalledWith('Tasks reordered successfully');
  });

  it('should not auto-complete sub-tasks when a parent task is marked completed', () => {
    storeMock.updateTask.mockReturnValue(
      of(
        createTask({
          id: 15,
          status: 'Completed',
        }),
      ),
    );
    component['editingTask'].set(
      createTask({
        id: 15,
        status: 'To Do',
        subTasks: [
          {
            assignees: [],
            id: 21,
            priority: 'Low',
            status: 'To Do',
            title: 'Incomplete child',
          },
        ],
      }),
    );

    component['onTaskFormSubmit']({
      status: 'Completed',
      title: 'Parent task',
    });

    expect(storeMock.completeTask).not.toHaveBeenCalled();
  });
});
