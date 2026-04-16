import { TestBed } from '@angular/core/testing';
import { ToastService } from 'app/components/toast/toast.service';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { of, Subject } from 'rxjs';
import { vi } from 'vitest';
import { Project, Task } from '../viewmodels/task';
import { CustomFieldService } from './custom-field-service';
import { ProjectNotificationSettingsService } from './project-notification-settings-service';
import { ProjectService } from './project-service';
import { StatusService } from './status-service';
import { TaskTrackerStore } from './store';
import { TagService } from './tag-service';
import { TaskListColumnService } from './task-list-column.service';
import { TaskService } from './task-service';
import { TaskTrackerSignalRService } from './task-tracker-signalr.service';
import { TemplateService } from './template-service';
import { UserSettingsService } from './user-settings-service';
import { VisionService } from './vision-service';

class MockBroadcastChannel {
  static channels: MockBroadcastChannel[] = [];
  readonly listeners = new Set<(event: MessageEvent<unknown>) => void>();

  constructor(public readonly name: string) {
    MockBroadcastChannel.channels.push(this);
  }

  addEventListener(type: string, listener: (event: MessageEvent<unknown>) => void) {
    if (type === 'message') {
      this.listeners.add(listener);
    }
  }

  removeEventListener(type: string, listener: (event: MessageEvent<unknown>) => void) {
    if (type === 'message') {
      this.listeners.delete(listener);
    }
  }

  postMessage(message: unknown) {
    for (const channel of MockBroadcastChannel.channels) {
      if (channel === this || channel.name !== this.name) {
        continue;
      }
      for (const listener of channel.listeners) {
        listener({ data: message } as MessageEvent<unknown>);
      }
    }
  }

  close() {
    this.listeners.clear();
    MockBroadcastChannel.channels = MockBroadcastChannel.channels.filter(
      (channel) => channel !== this,
    );
  }
}

describe('TaskTrackerStore', () => {
  let store: TaskTrackerStore;
  const toastServiceMock = {
    error: vi.fn(),
    success: vi.fn(),
  };
  const taskServiceMock = {
    completeTask: vi.fn(),
    updateTask: vi.fn(),
  };
  const customFieldServiceMock = {
    getProjectCustomFields: vi.fn(),
    getPersonalCustomFields: vi.fn(),
  };
  const taskListColumnServiceMock = {
    getColumns: vi.fn(),
    getPersonalColumns: vi.fn(),
    getTeamColumns: vi.fn(),
  };
  const statusServiceMock = {
    getProjectStatuses: vi.fn(),
    getPersonalStatuses: vi.fn(),
  };
  const userSettingsServiceMock = {
    getSettings: vi.fn(),
    updateSettings: vi.fn(),
  };
  const visionServiceMock = {
    getHierarchy: vi.fn(),
  };
  const applicationInsightsServiceMock = {
    trackOperationResult: vi.fn(),
  };
  const telemetryContextServiceMock = {
    recordAction: vi.fn(),
    setOperationContext: vi.fn(),
  };
  const projectNotificationSettingsServiceMock = {
    getSettings: vi.fn(),
    updateSettings: vi.fn(),
  };
  const projectServiceMock = {
    updateProject: vi.fn(),
  };

  beforeEach(() => {
    MockBroadcastChannel.channels = [];
    vi.stubGlobal('BroadcastChannel', MockBroadcastChannel);
    customFieldServiceMock.getProjectCustomFields.mockReset();
    customFieldServiceMock.getPersonalCustomFields.mockReset();
    customFieldServiceMock.getProjectCustomFields.mockReturnValue(of([]));
    customFieldServiceMock.getPersonalCustomFields.mockReturnValue(of([]));
    taskListColumnServiceMock.getColumns.mockReset();
    taskListColumnServiceMock.getPersonalColumns.mockReset();
    taskListColumnServiceMock.getTeamColumns.mockReset();
    taskListColumnServiceMock.getColumns.mockReturnValue(of({ columns: [] }));
    taskListColumnServiceMock.getPersonalColumns.mockReturnValue(of({ columns: [] }));
    taskListColumnServiceMock.getTeamColumns.mockReturnValue(of({ columns: [] }));
    statusServiceMock.getProjectStatuses.mockReset();
    statusServiceMock.getPersonalStatuses.mockReset();
    statusServiceMock.getProjectStatuses.mockReturnValue(of([]));
    statusServiceMock.getPersonalStatuses.mockReturnValue(of([]));
    userSettingsServiceMock.getSettings.mockReset();
    userSettingsServiceMock.updateSettings.mockReset();
    visionServiceMock.getHierarchy.mockReset();
    applicationInsightsServiceMock.trackOperationResult.mockReset();
    telemetryContextServiceMock.recordAction.mockReset();
    telemetryContextServiceMock.setOperationContext.mockReset();
    userSettingsServiceMock.getSettings.mockReturnValue(
      of({ subTasksEnabled: false, hideSubTasksInBoard: false }),
    );
    userSettingsServiceMock.updateSettings.mockReturnValue(
      of({ subTasksEnabled: false, hideSubTasksInBoard: false }),
    );
    visionServiceMock.getHierarchy.mockReturnValue(of([]));
    projectNotificationSettingsServiceMock.getSettings.mockReset();
    projectNotificationSettingsServiceMock.updateSettings.mockReset();
    projectNotificationSettingsServiceMock.getSettings.mockReturnValue(
      of({ taskAssignmentEmailEnabled: true }),
    );
    projectNotificationSettingsServiceMock.updateSettings.mockReturnValue(
      of({ taskAssignmentEmailEnabled: true }),
    );
    projectServiceMock.updateProject.mockReset();
    TestBed.configureTestingModule({
      providers: [
        TaskTrackerStore,
        { provide: TaskService, useValue: taskServiceMock },
        { provide: ProjectService, useValue: projectServiceMock },
        {
          provide: ProjectNotificationSettingsService,
          useValue: projectNotificationSettingsServiceMock,
        },
        { provide: TagService, useValue: {} },
        { provide: CustomFieldService, useValue: customFieldServiceMock },
        { provide: TaskListColumnService, useValue: taskListColumnServiceMock },
        { provide: StatusService, useValue: statusServiceMock },
        { provide: TemplateService, useValue: {} },
        { provide: UserSettingsService, useValue: userSettingsServiceMock },
        { provide: TaskTrackerSignalRService, useValue: {} },
        { provide: VisionService, useValue: visionServiceMock },
        { provide: ToastService, useValue: toastServiceMock },
        { provide: ApplicationInsightsService, useValue: applicationInsightsServiceMock },
        { provide: TelemetryContextService, useValue: telemetryContextServiceMock },
      ],
    });

    store = TestBed.inject(TaskTrackerStore);
    taskServiceMock.completeTask.mockReset();
    taskServiceMock.updateTask.mockReset();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    TestBed.resetTestingModule();
  });

  it('should keep edited title in local state when update response returns stale title', () => {
    const originalTask = createTask(1, 'Original Title');
    store.tasks.set([originalTask]);
    store.myTasks.set([originalTask]);

    taskServiceMock.updateTask.mockReturnValue(of(createTask(1, 'Original Title')));

    store.updateTask(1, { title: 'Updated Title' }).subscribe((updatedTask) => {
      expect(updatedTask.title).toBe('Updated Title');
    });

    expect(store.tasks()[0].title).toBe('Updated Title');
    expect(store.myTasks()[0].title).toBe('Updated Title');
  });

  it('should still call the API when local sub-task summaries are stale and incomplete', async () => {
    const parentTask = createTask(1, 'Parent task');
    parentTask.subTasks = [
      {
        assignees: [],
        id: 2,
        priority: 'Low',
        status: 'To Do',
        title: 'Child task',
      },
    ];
    store.tasks.set([parentTask]);
    store.myTasks.set([parentTask]);
    taskServiceMock.completeTask.mockReturnValue(of({ ...parentTask, status: 'Completed' }));

    await expect(
      new Promise((resolve, reject) => {
        store.completeTask(1).subscribe({
          next: resolve,
          error: reject,
        });
      }),
    ).resolves.toMatchObject({
      id: 1,
      status: 'Completed',
    });

    expect(taskServiceMock.completeTask).toHaveBeenCalledWith(1);
    expect(store.tasks()[0].status).toBe('Completed');
    expect(store.myTasks()[0].status).toBe('Completed');
  });

  it('should apply task title updates broadcast from another tab', () => {
    const originalTask = createTask(1, 'Original Title');
    store.tasks.set([originalTask]);
    store.myTasks.set([originalTask]);

    const externalChannel = new MockBroadcastChannel('task-tracker-task-sync');
    externalChannel.postMessage({
      sourceId: 'other-tab',
      action: 'task-upsert',
      task: createTask(1, 'Updated From Another Tab'),
    });

    expect(store.tasks()[0].title).toBe('Updated From Another Tab');
    expect(store.myTasks()[0].title).toBe('Updated From Another Tab');
  });

  it('should dedupe project custom field requests when data is already loaded', () => {
    store.loadProjectCustomFields(5);
    store.loadProjectCustomFields(5);

    expect(customFieldServiceMock.getProjectCustomFields).toHaveBeenCalledTimes(1);
  });

  it('should dedupe project custom field requests while a request is in flight', () => {
    const subject = new Subject<[]>();
    customFieldServiceMock.getProjectCustomFields.mockReturnValue(subject.asObservable());

    store.loadProjectCustomFields(5);
    store.loadProjectCustomFields(5);

    expect(customFieldServiceMock.getProjectCustomFields).toHaveBeenCalledTimes(1);
    subject.next([]);
    subject.complete();
  });

  it('should force refetch project custom fields when requested', () => {
    store.loadProjectCustomFields(5);
    store.loadProjectCustomFields(5, true);

    expect(customFieldServiceMock.getProjectCustomFields).toHaveBeenCalledTimes(2);
  });

  it('should dedupe personal custom field requests when empty data is already loaded', () => {
    store.loadPersonalCustomFields();
    store.loadPersonalCustomFields();

    expect(customFieldServiceMock.getPersonalCustomFields).toHaveBeenCalledTimes(1);
  });

  it('should force refetch personal custom fields when requested', () => {
    store.loadPersonalCustomFields();
    store.loadPersonalCustomFields(true);

    expect(customFieldServiceMock.getPersonalCustomFields).toHaveBeenCalledTimes(2);
  });

  it('should dedupe user settings requests after first successful load', () => {
    store.loadUserSettings();
    store.loadUserSettings();

    expect(userSettingsServiceMock.getSettings).toHaveBeenCalledTimes(1);
  });

  it('should force refetch user settings when requested', () => {
    store.loadUserSettings();
    store.loadUserSettings(true);

    expect(userSettingsServiceMock.getSettings).toHaveBeenCalledTimes(2);
  });

  it('should send full project data when updating a partial project payload', () => {
    const project = createProject();
    const updatedProject: Project = { ...project, isArchived: true };

    store.projects.set([project]);
    projectServiceMock.updateProject.mockReturnValue(of(updatedProject));

    store.updateProject(project.id, { isArchived: true }).subscribe();

    expect(projectServiceMock.updateProject).toHaveBeenCalledWith(project.id, updatedProject);
    expect(store.projects()).toEqual([updatedProject]);
  });

  it('should load project notification settings once by default', () => {
    store.loadProjectNotificationSettings(5);
    store.loadProjectNotificationSettings(5);

    expect(projectNotificationSettingsServiceMock.getSettings).toHaveBeenCalledTimes(1);
  });

  it('should update project notification settings optimistically', () => {
    store.updateProjectNotificationSettings(5, { taskAssignmentEmailEnabled: false }).subscribe();

    expect(projectNotificationSettingsServiceMock.updateSettings).toHaveBeenCalledWith(5, {
      taskAssignmentEmailEnabled: false,
    });
    expect(store.projectNotificationSettings().get(5)).toEqual({
      taskAssignmentEmailEnabled: true,
    });
  });

  it('should load projects when selecting my team', () => {
    const loadMyProjectsSpy = vi.spyOn(store, 'loadMyProjects').mockImplementation(() => void 0);
    const loadTeamColumnsSpy = vi.spyOn(store, 'loadTeamColumns').mockImplementation(() => void 0);
    const loadUserSettingsSpy = vi
      .spyOn(store, 'loadUserSettings')
      .mockImplementation(() => void 0);
    const loadMyTeamTasksSpy = vi.spyOn(store, 'loadMyTeamTasks').mockImplementation(() => void 0);

    store.selectMyTeam();

    expect(loadMyProjectsSpy).toHaveBeenCalledOnce();
    expect(loadTeamColumnsSpy).toHaveBeenCalledOnce();
    expect(loadUserSettingsSpy).toHaveBeenCalledOnce();
    expect(loadMyTeamTasksSpy).toHaveBeenCalledOnce();
  });

  it('should track hierarchy load operation success telemetry', () => {
    visionServiceMock.getHierarchy.mockReturnValue(of([]));

    store.loadHierarchy();

    expect(applicationInsightsServiceMock.trackOperationResult).toHaveBeenCalledWith(
      expect.objectContaining({
        feature: 'task-tracker',
        operationName: 'TaskTracker.Hierarchy.Load',
        retryCount: 0,
        success: true,
      }),
    );
  });
});

function createTask(id: number, title: string): Task {
  return {
    id,
    title,
    status: 'To Do',
    priority: 'Medium',
    assignees: [],
    tags: [],
    owner: {
      id: 'owner-id',
      email: 'owner@example.com',
      displayName: 'Owner',
    },
    createdUtc: Date.now(),
    createdBy: 'Owner',
    customFieldValues: [],
  };
}

function createProject(overrides: Partial<Project> = {}): Project {
  return {
    completedTaskCount: 1,
    createdBy: 'DOMAIN\\reviewer',
    createdUtc: 1739836800000,
    currentUserRole: 'Admin',
    description: 'Project description',
    id: 42,
    isArchived: false,
    members: [],
    name: 'Project Alpha',
    subTaskAssigneesEnabled: true,
    subTasksEnabled: true,
    tags: [],
    taskCount: 3,
    ...overrides,
  };
}
