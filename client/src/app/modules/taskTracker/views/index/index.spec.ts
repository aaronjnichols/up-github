import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { of, throwError } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { TaskEditorDraftStore } from '../../components/task-form/task-editor-draft-store';
import { TaskTrackerStore } from '../../services/store';
import { Project, StatusDefinition, Task } from '../../viewmodels/task';
import { Index } from './index';

describe('Index', () => {
  let component: Index;
  let fixture: ComponentFixture<Index>;
  let taskEditorDraftStore: TaskEditorDraftStore;
  let storeMock: {
    completeTask: ReturnType<typeof vi.fn>;
    createCustomField: ReturnType<typeof vi.fn>;
    createStatus: ReturnType<typeof vi.fn>;
    createTag: ReturnType<typeof vi.fn>;
    createTask: ReturnType<typeof vi.fn>;
    currentStatuses: ReturnType<typeof signal<StatusDefinition[]>>;
    deleteCustomField: ReturnType<typeof vi.fn>;
    deleteStatus: ReturnType<typeof vi.fn>;
    deleteTag: ReturnType<typeof vi.fn>;
    deleteTask: ReturnType<typeof vi.fn>;
    hideCompleted: ReturnType<typeof signal<boolean>>;
    loadMyTags: ReturnType<typeof vi.fn>;
    loadMyTasks: ReturnType<typeof vi.fn>;
    loadPersonalColumns: ReturnType<typeof vi.fn>;
    loadingTasks: ReturnType<typeof signal<boolean>>;
    myTags: ReturnType<typeof signal<unknown[]>>;
    personalBoardCardFields: ReturnType<typeof signal<string[]>>;
    personalColumns: ReturnType<typeof signal<unknown[]>>;
    personalCustomFields: ReturnType<typeof signal<unknown[]>>;
    personalStatuses: ReturnType<typeof signal<StatusDefinition[]>>;
    projectSidebarCollapsed: ReturnType<typeof signal<boolean>>;
    projects: ReturnType<typeof signal<Project[]>>;
    reorderStatuses: ReturnType<typeof vi.fn>;
    reorderTasks: ReturnType<typeof vi.fn>;
    resetPersonalColumns: ReturnType<typeof vi.fn>;
    saveBoardCardConfig: ReturnType<typeof vi.fn>;
    savePersonalColumns: ReturnType<typeof vi.fn>;
    selectedProjectId: ReturnType<typeof signal<number | null>>;
    selectMyTasks: ReturnType<typeof vi.fn>;
    taskFilter: ReturnType<typeof signal<string>>;
    tasks: ReturnType<typeof signal<Task[]>>;
    uncompleteTask: ReturnType<typeof vi.fn>;
    updateCustomField: ReturnType<typeof vi.fn>;
    updateStatus: ReturnType<typeof vi.fn>;
    updateTag: ReturnType<typeof vi.fn>;
    updateTask: ReturnType<typeof vi.fn>;
    updateTaskStatus: ReturnType<typeof vi.fn>;
    updateUserSettings: ReturnType<typeof vi.fn>;
    addCustomFieldOption: ReturnType<typeof vi.fn>;
    deleteCustomFieldOption: ReturnType<typeof vi.fn>;
    userSettings: ReturnType<
      typeof signal<{ subTasksEnabled: boolean; hideSubTasksInBoard: boolean }>
    >;
    visibleColumns: ReturnType<typeof signal<unknown[]>>;
  };
  let toastServiceMock: {
    error: ReturnType<typeof vi.fn>;
    success: ReturnType<typeof vi.fn>;
  };

  const personalStatuses: StatusDefinition[] = [
    {
      color: '#64748b',
      id: 1,
      isSystem: true,
      name: 'To Do',
      sortOrder: 0,
    },
    {
      color: '#22c55e',
      id: 2,
      isSystem: true,
      name: 'Completed',
      sortOrder: 1,
    },
  ];

  const createTask = (overrides: Partial<Task> = {}): Task => ({
    assignees: [],
    createdBy: 'Playwright User',
    createdUtc: 1739836800000,
    customFieldValues: [],
    id: 1,
    owner: {
      displayName: 'Playwright User',
      email: 'playwright.user@atwell.com',
      id: 'user-1',
    },
    priority: 'Medium',
    status: 'To Do',
    tags: [],
    title: 'Task Alpha',
    ...overrides,
  });

  beforeEach(async () => {
    toastServiceMock = {
      error: vi.fn(),
      success: vi.fn(),
    };

    storeMock = {
      completeTask: vi.fn(() => of(createTask({ id: 1, status: 'Completed' }))),
      createCustomField: vi.fn(() => of({})),
      createStatus: vi.fn(() => of({})),
      createTag: vi.fn(() => of({})),
      createTask: vi.fn(() => of(createTask({ id: 99 }))),
      currentStatuses: signal(personalStatuses),
      deleteCustomField: vi.fn(() => of(void 0)),
      deleteStatus: vi.fn(() => of(void 0)),
      deleteTag: vi.fn(() => of(void 0)),
      deleteTask: vi.fn(() => of(void 0)),
      hideCompleted: signal(true),
      loadMyTags: vi.fn(),
      loadMyTasks: vi.fn(),
      loadPersonalColumns: vi.fn(),
      loadingTasks: signal(false),
      myTags: signal([]),
      personalBoardCardFields: signal(['title', 'priority', 'dueDate', 'assignees']),
      personalColumns: signal([]),
      personalCustomFields: signal([]),
      personalStatuses: signal(personalStatuses),
      projectSidebarCollapsed: signal(false),
      projects: signal<Project[]>([]),
      reorderStatuses: vi.fn(() => of(void 0)),
      reorderTasks: vi.fn(() => of([])),
      resetPersonalColumns: vi.fn(() => of({ columns: [] })),
      saveBoardCardConfig: vi.fn(() => of(void 0)),
      savePersonalColumns: vi.fn(() => of({ columns: [] })),
      selectedProjectId: signal<number | null>(null),
      selectMyTasks: vi.fn(),
      taskFilter: signal(''),
      tasks: signal<Task[]>([]),
      uncompleteTask: vi.fn(() => of(createTask({ id: 1, status: 'To Do' }))),
      updateCustomField: vi.fn(() => of({})),
      updateStatus: vi.fn(() => of({})),
      updateTag: vi.fn(() => of({})),
      updateTask: vi.fn(() => of(createTask())),
      updateTaskStatus: vi.fn(() => of(createTask({ status: 'Completed' }))),
      updateUserSettings: vi.fn(() =>
        of({
          hideSubTasksInBoard: true,
          subTasksEnabled: true,
        }),
      ),
      addCustomFieldOption: vi.fn(() => of({})),
      deleteCustomFieldOption: vi.fn(() => of(void 0)),
      userSettings: signal({
        subTasksEnabled: true,
        hideSubTasksInBoard: false,
      }),
      visibleColumns: signal([]),
    };

    await TestBed.configureTestingModule({
      imports: [Index],
      providers: [
        provideZonelessChangeDetection(),
        TaskEditorDraftStore,
        {
          provide: Router,
          useValue: {
            navigate: vi.fn(),
          },
        },
        {
          provide: TaskTrackerStore,
          useValue: storeMock,
        },
        {
          provide: ToastService,
          useValue: toastServiceMock,
        },
      ],
    })
      .overrideComponent(Index, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(Index);
    component = fixture.componentInstance;
    taskEditorDraftStore = fixture.componentRef.injector.get(TaskEditorDraftStore);
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should select my tasks on init', () => {
    expect(storeMock.selectMyTasks).toHaveBeenCalledOnce();
  });

  it('should filter tasks differently for board and list views', () => {
    storeMock.tasks.set([
      createTask({
        id: 1,
        priority: 'High',
        projectId: 15,
        status: 'To Do',
        title: 'Alpha Root',
      }),
      createTask({
        id: 2,
        parentTaskId: 1,
        projectId: 15,
        status: 'To Do',
        title: 'Alpha Child',
      }),
      createTask({
        id: 3,
        projectId: 15,
        status: 'Completed',
        title: 'Alpha Complete',
      }),
    ]);
    storeMock.taskFilter.set('alpha');
    storeMock.hideCompleted.set(true);
    storeMock.userSettings.set({
      hideSubTasksInBoard: true,
      subTasksEnabled: true,
    });

    component['viewTab'].set('board');
    fixture.detectChanges();

    expect(component['filteredTasks']().map((task) => task.id)).toEqual([1]);

    component['viewTab'].set('list');
    fixture.detectChanges();

    expect(component['filteredTasks']().map((task) => task.id)).toEqual([1, 2]);
  });

  it('should create a task using the selected project when no task is being edited', () => {
    storeMock.selectedProjectId.set(55);

    component['onTaskFormSubmit']({ title: 'New task' });

    expect(storeMock.createTask).toHaveBeenCalledWith({
      parentTaskId: undefined,
      projectId: 55,
      title: 'New task',
    });
  });

  it('should collapse the projects sidebar when the task panel opens', () => {
    component['onCreateTask']();
    fixture.detectChanges();

    expect(storeMock.projectSidebarCollapsed()).toBe(true);
  });

  it('should build project assignee options from project members for my tasks', () => {
    storeMock.projects.set([
      {
        id: 15,
        name: 'Project A',
        description: 'Desc',
        createdUtc: 0,
        createdBy: 'Owner',
        currentUserRole: 'Admin',
        taskCount: 1,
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
        projectAssigneeOptions: () => Map<
          number,
          { id: string; email: string; displayName: string; photoUrl?: string }[]
        >;
      }
    ).projectAssigneeOptions();

    expect(projectAssigneeOptions.get(15)).toEqual([
      {
        id: 'member-1',
        email: 'projectmember@atwell.com',
        displayName: 'Project Member',
        photoUrl: undefined,
      },
    ]);
  });

  it('should update an existing task when editing', () => {
    component['editingTask'].set(createTask({ id: 12, title: 'Existing task' }));

    component['onTaskFormSubmit']({ title: 'Updated task' });

    expect(storeMock.updateTask).toHaveBeenCalledWith(12, { title: 'Updated task' });
  });

  it('should clear the draft store when opening and closing the task editor', () => {
    const clearSpy = vi.spyOn(taskEditorDraftStore, 'clear');

    component['onCreateTask']();
    component['onCreateSubTask'](25);
    component['onEditTask'](createTask({ id: 12, title: 'Existing task' }));
    component['onCloseTaskModal']();

    expect(clearSpy).toHaveBeenCalledTimes(4);
  });

  it('should create a sub-task under the parent task project', () => {
    storeMock.tasks.set([
      createTask({
        id: 25,
        projectId: 25,
        title: 'Parent task',
      }),
    ]);

    component['onCreateSubTask'](25);
    component['onTaskFormSubmit']({ title: 'Child task' });

    expect(storeMock.createTask).toHaveBeenCalledWith({
      parentTaskId: 25,
      projectId: 25,
      title: 'Child task',
    });
  });

  it('should not auto-complete sub-tasks when a parent task is marked completed', () => {
    storeMock.updateTask.mockReturnValue(
      of(
        createTask({
          id: 15,
          status: 'Completed',
          subTasks: [
            {
              assignees: [],
              id: 21,
              priority: 'Low',
              status: 'To Do',
              title: 'Incomplete child',
            },
            {
              assignees: [],
              completedAt: '2026-03-10T12:00:00.000Z',
              id: 22,
              priority: 'Low',
              status: 'Completed',
              title: 'Done child',
            },
          ],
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
          {
            assignees: [],
            completedAt: '2026-03-10T12:00:00.000Z',
            id: 22,
            priority: 'Low',
            status: 'Completed',
            title: 'Done child',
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

  it('should update board task status and show a success toast', () => {
    vi.useFakeTimers();

    component['onTaskStatusChanged']({
      newIndex: 0,
      newStatus: 'Completed',
      taskId: 7,
    });

    vi.runAllTimers();

    expect(storeMock.updateTaskStatus).toHaveBeenCalledWith(7, 'Completed', 0);
    expect(toastServiceMock.success).toHaveBeenCalledWith('Task status updated successfully');
  });

  it('should show an error toast when a reorder fails', () => {
    vi.useFakeTimers();
    storeMock.reorderTasks.mockReturnValue(
      throwError(() => ({
        error: {
          error: 'Could not persist order',
        },
      })),
    );

    component['onTaskReordered']({
      taskOrders: [{ orderIndex: 0, taskId: 7 }],
    });

    vi.runAllTimers();

    expect(storeMock.reorderTasks).toHaveBeenCalledWith([{ orderIndex: 0, taskId: 7 }]);
    expect(toastServiceMock.error).toHaveBeenCalledWith(
      'Reorder Failed',
      'Could not persist order',
    );
  });
});
