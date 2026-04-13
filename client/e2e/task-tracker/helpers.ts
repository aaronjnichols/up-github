import type { Page, Route } from '@playwright/test';

type UserInfo = {
  id: string;
  email: string;
  displayName: string;
  photoUrl?: string;
};

type TaskTrackerProject = {
  id: number;
  name: string;
  description?: string;
  createdUtc: number;
  createdBy: string;
  currentUserRole: 'Admin' | 'User';
  taskCount: number;
  completedTaskCount: number;
  subTasksEnabled: boolean;
  subTaskAssigneesEnabled: boolean;
  members: {
    id: number;
    user: UserInfo;
    role: 'Admin' | 'User';
    createdUtc: number;
  }[];
  tags: {
    id: number;
    name: string;
    color?: string;
    owner?: UserInfo;
    projectId?: number;
    createdUtc: number;
    createdBy: string;
  }[];
};

type TaskTrackerTask = {
  id: number;
  projectId?: number;
  projectName?: string;
  owner: UserInfo;
  title: string;
  description?: string;
  dueDate?: string | null;
  priority: 'Low' | 'Medium' | 'High';
  status: string;
  completedAt?: string;
  completedBy?: string;
  assignees: {
    id: number;
    user: UserInfo;
    createdUtc: number;
  }[];
  tags: {
    id: number;
    name: string;
    color?: string;
    owner?: UserInfo;
    projectId?: number;
    createdUtc: number;
    createdBy: string;
  }[];
  customFieldValues?: unknown[];
  createdUtc: number;
  createdBy: string;
  orderIndex?: number | null;
  parentTaskId?: number | null;
  parentTaskTitle?: string | null;
  subTasks?: {
    id: number;
    title: string;
    status: string;
    priority: 'Low' | 'Medium' | 'High';
    dueDate?: string | null;
    assignees: {
      id: number;
      user: UserInfo;
      createdUtc: number;
    }[];
    completedAt?: string;
    orderIndex?: number | null;
  }[];
};

type StatusDefinition = {
  id: number;
  name: string;
  color: string;
  sortOrder: number;
  isSystem: boolean;
  projectId?: number;
};

type TaskListColumnViewModel = {
  columnKey: string;
  label: string;
  columnType: 'System' | 'Custom';
  isVisible: boolean;
  sortOrder: number;
};

type ProjectTemplate = {
  id: number;
  name: string;
  description?: string;
  createdUtc: number;
  createdBy: string;
  currentUserRole: 'Admin' | 'User';
  members: {
    id: number;
    user: UserInfo;
    role: 'Admin' | 'User';
    createdUtc: number;
  }[];
  tasks: {
    id: number;
    title: string;
    description?: string;
    priority: 'Low' | 'Medium' | 'High';
    status: string;
    relativeDueDateDays?: number;
  }[];
  customFields: unknown[];
  columns: TaskListColumnViewModel[];
};

type UserSettings = {
  subTasksEnabled: boolean;
  hideSubTasksInBoard: boolean;
};

type ProjectNotificationSettings = {
  taskAssignmentEmailEnabled: boolean;
};

type CreateProjectPayload = {
  name: string;
  description: string;
  subTasksEnabled: boolean;
  subTaskAssigneesEnabled: boolean;
  templateId: number | null;
};

type UpdateProjectPayload = Partial<TaskTrackerProject> & {
  name?: string;
  description?: string;
  subTasksEnabled?: boolean;
  subTaskAssigneesEnabled?: boolean;
};

type CreateTaskPayload = Partial<TaskTrackerTask>;
type UpdateTaskPayload = Partial<TaskTrackerTask>;
type ReorderTasksPayload = {
  taskOrders: { taskId: number; orderIndex: number }[];
};

type SetupTaskTrackerApiOptions = {
  personalColumns?: TaskListColumnViewModel[];
  personalStatuses?: StatusDefinition[];
  projectColumns?: Record<number, TaskListColumnViewModel[]>;
  projectNotificationSettings?: Record<number, ProjectNotificationSettings>;
  projectStatuses?: Record<number, StatusDefinition[]>;
  projects?: TaskTrackerProject[];
  settings?: UserSettings;
  tasks?: TaskTrackerTask[];
  templates?: ProjectTemplate[];
};

export type TaskTrackerE2eState = {
  completeTaskIds: number[];
  createProjectPayloads: CreateProjectPayload[];
  createTaskPayloads: CreateTaskPayload[];
  projects: TaskTrackerProject[];
  projectNotificationSettings: Record<number, ProjectNotificationSettings>;
  reorderTaskPayloads: ReorderTasksPayload[];
  settings: UserSettings;
  tasks: TaskTrackerTask[];
  templates: ProjectTemplate[];
  uncompleteTaskIds: number[];
  updateProjectNotificationSettingsPayloads: {
    payload: ProjectNotificationSettings;
    projectId: number;
  }[];
  updateProjectPayloads: { projectId: number; payload: UpdateProjectPayload }[];
  updateSettingsPayloads: UserSettings[];
  updateTaskPayloads: { payload: UpdateTaskPayload; taskId: number }[];
};

const currentUser = {
  claims: [],
  id: 'user-1',
  name: 'AHI\\playwright.user',
};

const currentUserInfo: UserInfo = {
  displayName: 'Playwright User',
  email: 'playwright.user@atwell.com',
  id: 'user-1',
};

const navItems = [
  {
    description: 'Home',
    externalURI: '',
    iconCode: 'home',
    id: 1,
    isBeta: false,
    isEnabled: true,
    name: 'Home',
    openInNewTab: false,
    requiredBrowser: null,
    routeCode: 'home',
    securityGroups: '',
  },
  {
    description: 'Task Tracker',
    externalURI: '',
    iconCode: 'task_alt',
    id: 2,
    isBeta: false,
    isEnabled: true,
    name: 'Task Tracker',
    openInNewTab: false,
    requiredBrowser: null,
    routeCode: 'task-tracker',
    securityGroups: '',
  },
];

const defaultColumns = (): TaskListColumnViewModel[] => [
  {
    columnKey: 'system:Id',
    columnType: 'System',
    isVisible: false,
    label: 'ID',
    sortOrder: 0,
  },
  {
    columnKey: 'system:Title',
    columnType: 'System',
    isVisible: true,
    label: 'Title',
    sortOrder: 1,
  },
  {
    columnKey: 'system:Project',
    columnType: 'System',
    isVisible: true,
    label: 'Project',
    sortOrder: 2,
  },
  {
    columnKey: 'system:Status',
    columnType: 'System',
    isVisible: true,
    label: 'Status',
    sortOrder: 3,
  },
  {
    columnKey: 'system:Priority',
    columnType: 'System',
    isVisible: true,
    label: 'Priority',
    sortOrder: 4,
  },
  {
    columnKey: 'system:AssignedTo',
    columnType: 'System',
    isVisible: true,
    label: 'Assigned To',
    sortOrder: 5,
  },
  {
    columnKey: 'system:DueDate',
    columnType: 'System',
    isVisible: true,
    label: 'Due Date',
    sortOrder: 6,
  },
  {
    columnKey: 'system:QuickComplete',
    columnType: 'System',
    isVisible: true,
    label: 'Quick Complete',
    sortOrder: 10,
  },
];

const personalStatuses = (): StatusDefinition[] => [
  { color: '#64748b', id: 1, isSystem: true, name: 'To Do', sortOrder: 0 },
  { color: '#3b82f6', id: 2, isSystem: true, name: 'In Progress', sortOrder: 1 },
  { color: '#22c55e', id: 3, isSystem: true, name: 'Completed', sortOrder: 2 },
];

const projectStatuses = (projectId: number): StatusDefinition[] => [
  { color: '#64748b', id: projectId * 10 + 1, isSystem: true, name: 'To Do', projectId, sortOrder: 0 },
  { color: '#3b82f6', id: projectId * 10 + 2, isSystem: true, name: 'In Progress', projectId, sortOrder: 1 },
  { color: '#22c55e', id: projectId * 10 + 3, isSystem: true, name: 'Completed', projectId, sortOrder: 2 },
];

const defaultSettings = (): UserSettings => ({
  hideSubTasksInBoard: false,
  subTasksEnabled: true,
});

const seedProjects = (): TaskTrackerProject[] => [
  {
    completedTaskCount: 1,
    createdBy: currentUser.name,
    createdUtc: 1739836800000,
    currentUserRole: 'Admin',
    description: 'Seeded project for Task Tracker tests',
    id: 101,
    members: [
      {
        createdUtc: 1739836800000,
        id: 1,
        role: 'Admin',
        user: currentUserInfo,
      },
    ],
    name: 'Existing Project',
    subTaskAssigneesEnabled: true,
    subTasksEnabled: true,
    tags: [],
    taskCount: 3,
  },
];

const seedTasks = (): TaskTrackerTask[] => [
  {
    assignees: [
      {
        createdUtc: 1739836800000,
        id: 1,
        user: currentUserInfo,
      },
    ],
    createdBy: currentUser.name,
    createdUtc: 1739836800000,
    customFieldValues: [],
    description: 'Top level project task',
    dueDate: '2026-03-20T12:00:00.000Z',
    id: 201,
    orderIndex: 0,
    owner: currentUserInfo,
    priority: 'High',
    projectId: 101,
    projectName: 'Existing Project',
    status: 'To Do',
    tags: [],
    title: 'Project Task Alpha',
  },
  {
    assignees: [
      {
        createdUtc: 1739836800000,
        id: 2,
        user: currentUserInfo,
      },
    ],
    completedAt: '2026-03-08T12:00:00.000Z',
    completedBy: currentUser.name,
    createdBy: currentUser.name,
    createdUtc: 1739836800000,
    customFieldValues: [],
    description: 'Completed project task',
    dueDate: '2026-03-16T12:00:00.000Z',
    id: 202,
    orderIndex: 1,
    owner: currentUserInfo,
    priority: 'Medium',
    projectId: 101,
    projectName: 'Existing Project',
    status: 'Completed',
    tags: [],
    title: 'Project Task Done',
  },
  {
    assignees: [
      {
        createdUtc: 1739836800000,
        id: 3,
        user: currentUserInfo,
      },
    ],
    createdBy: currentUser.name,
    createdUtc: 1739836800000,
    customFieldValues: [],
    description: 'Personal parent task',
    id: 301,
    orderIndex: 0,
    owner: currentUserInfo,
    priority: 'Medium',
    status: 'To Do',
    subTasks: [
      {
        assignees: [],
        id: 302,
        orderIndex: 0,
        priority: 'Low',
        status: 'To Do',
        title: 'Personal Sub-task',
      },
    ],
    tags: [],
    title: 'Personal Parent Task',
  },
  {
    assignees: [],
    createdBy: currentUser.name,
    createdUtc: 1739836800000,
    customFieldValues: [],
    description: 'Child task for personal board visibility',
    id: 302,
    orderIndex: 0,
    owner: currentUserInfo,
    parentTaskId: 301,
    parentTaskTitle: 'Personal Parent Task',
    priority: 'Low',
    status: 'To Do',
    tags: [],
    title: 'Personal Sub-task',
  },
];

const seedTemplates = (): ProjectTemplate[] => [];

const clone = <T>(value: T): T => JSON.parse(JSON.stringify(value));

const json = async (route: Route, body: unknown, status = 200) => {
  await route.fulfill({
    body: JSON.stringify(body),
    contentType: 'application/json',
    status,
  });
};

const getNextId = (values: number[]) => (values.length === 0 ? 1 : Math.max(...values) + 1);

const getPathname = (route: Route) => new URL(route.request().url()).pathname;

const ensureProjectCounts = (projects: TaskTrackerProject[], tasks: TaskTrackerTask[]) =>
  projects.map((project) => {
    const projectTasks = tasks.filter((task) => task.projectId === project.id);
    return {
      ...project,
      completedTaskCount: projectTasks.filter((task) => task.status === 'Completed').length,
      taskCount: projectTasks.length,
    };
  });

const hydrateSubTasks = (tasks: TaskTrackerTask[]) =>
  tasks.map((task) => {
    if (task.parentTaskId) {
      return { ...task, subTasks: undefined };
    }
    return {
      ...task,
      subTasks: tasks
        .filter((candidate) => candidate.parentTaskId === task.id)
        .map((subTask) => ({
          assignees: subTask.assignees,
          completedAt: subTask.completedAt,
          dueDate: subTask.dueDate,
          id: subTask.id,
          orderIndex: subTask.orderIndex ?? null,
          priority: subTask.priority,
          status: subTask.status,
          title: subTask.title,
        })),
    };
  });

const setProjectNames = (tasks: TaskTrackerTask[], projects: TaskTrackerProject[]) =>
  tasks.map((task) => ({
    ...task,
    projectName: task.projectId
      ? projects.find((project) => project.id === task.projectId)?.name
      : undefined,
  }));

const updateTaskState = (
  tasks: TaskTrackerTask[],
  taskId: number,
  payload: UpdateTaskPayload,
  projects: TaskTrackerProject[],
) => {
  const updatedTasks = tasks.map((task) =>
    task.id === taskId
      ? {
          ...task,
          ...payload,
          assignees: payload.projectId === undefined ? (payload.assignees ?? task.assignees) : (payload.projectId ? (payload.assignees ?? task.assignees) : []),
          completedAt:
            payload.status === 'Completed'
              ? (task.completedAt ?? '2026-03-10T12:00:00.000Z')
              : payload.status && payload.status !== 'Completed'
                ? undefined
                : task.completedAt,
          completedBy:
            payload.status === 'Completed'
              ? (task.completedBy ?? currentUser.name)
              : payload.status && payload.status !== 'Completed'
                ? undefined
                : task.completedBy,
          parentTaskTitle:
            payload.parentTaskId === undefined
              ? task.parentTaskTitle
              : tasks.find((candidate) => candidate.id === payload.parentTaskId)?.title ?? null,
          projectName:
            payload.projectId === undefined
              ? task.projectName
              : projects.find((project) => project.id === payload.projectId)?.name,
        }
      : task,
  );

  return hydrateSubTasks(setProjectNames(updatedTasks, projects));
};

const completeTask = (tasks: TaskTrackerTask[], taskId: number) =>
  hydrateSubTasks(
    tasks.map((task) =>
      task.id === taskId
        ? {
            ...task,
            completedAt: '2026-03-10T12:00:00.000Z',
            completedBy: currentUser.name,
            status: 'Completed',
          }
        : task,
    ),
  );

const uncompleteTask = (
  tasks: TaskTrackerTask[],
  taskId: number,
  statuses: StatusDefinition[],
) => {
  const fallbackStatus = statuses.find((status) => status.name !== 'Completed')?.name ?? 'To Do';
  return hydrateSubTasks(
    tasks.map((task) =>
      task.id === taskId
        ? {
            ...task,
            completedAt: undefined,
            completedBy: undefined,
            status: fallbackStatus,
          }
        : task,
    ),
  );
};

const reorderTasks = (tasks: TaskTrackerTask[], payload: ReorderTasksPayload) => {
  const byId = new Map(tasks.map((task) => [task.id, { ...task }]));
  for (const order of payload.taskOrders) {
    const task = byId.get(order.taskId);
    if (task) {
      task.orderIndex = order.orderIndex;
    }
  }

  const ordered = Array.from(byId.values()).sort((left, right) => {
    const leftOrder = left.orderIndex ?? Number.MAX_SAFE_INTEGER;
    const rightOrder = right.orderIndex ?? Number.MAX_SAFE_INTEGER;

    if (leftOrder !== rightOrder) {
      return leftOrder - rightOrder;
    }

    return left.id - right.id;
  });

  return hydrateSubTasks(ordered);
};

const createTask = (
  tasks: TaskTrackerTask[],
  payload: CreateTaskPayload,
  projects: TaskTrackerProject[],
): TaskTrackerTask[] => {
  const nextId = getNextId(tasks.map((task) => task.id));
  const parentTask = payload.parentTaskId
    ? tasks.find((task) => task.id === payload.parentTaskId)
    : undefined;
  const project = payload.projectId
    ? projects.find((candidate) => candidate.id === payload.projectId)
    : undefined;
  const createdTask: TaskTrackerTask = {
    assignees: payload.projectId ? (payload.assignees ?? []) : [],
    createdBy: currentUser.name,
    createdUtc: 1739836800000,
    customFieldValues: payload.customFieldValues ?? [],
    description: payload.description,
    dueDate: payload.dueDate ?? null,
    id: nextId,
    orderIndex:
      payload.orderIndex ??
      tasks.filter(
        (task) =>
          (task.projectId ?? null) === (payload.projectId ?? null) &&
          (task.parentTaskId ?? null) === (payload.parentTaskId ?? null),
      ).length,
    owner: currentUserInfo,
    parentTaskId: payload.parentTaskId ?? null,
    parentTaskTitle: parentTask?.title ?? null,
    priority: payload.priority ?? 'Medium',
    projectId: payload.projectId,
    projectName: project?.name,
    status: payload.status ?? 'To Do',
    tags: payload.tags ?? [],
    title: payload.title ?? 'Untitled Task',
  };

  return hydrateSubTasks(setProjectNames([...tasks, createdTask], projects));
};

export async function setupTaskTrackerApi(
  page: Page,
  options: SetupTaskTrackerApiOptions = {},
): Promise<TaskTrackerE2eState> {
  const state: TaskTrackerE2eState = {
    completeTaskIds: [],
    createProjectPayloads: [],
    createTaskPayloads: [],
    projects: ensureProjectCounts(clone(options.projects ?? seedProjects()), clone(options.tasks ?? seedTasks())),
    projectNotificationSettings: clone(options.projectNotificationSettings ?? {}),
    reorderTaskPayloads: [],
    settings: clone(options.settings ?? defaultSettings()),
    tasks: hydrateSubTasks(setProjectNames(clone(options.tasks ?? seedTasks()), clone(options.projects ?? seedProjects()))),
    templates: clone(options.templates ?? seedTemplates()),
    uncompleteTaskIds: [],
    updateProjectNotificationSettingsPayloads: [],
    updateProjectPayloads: [],
    updateSettingsPayloads: [],
    updateTaskPayloads: [],
  };
  const projectColumnState = new Map<number, TaskListColumnViewModel[]>(
    Object.entries(options.projectColumns ?? {}).map(([projectId, columns]) => [
      Number(projectId),
      clone(columns),
    ]),
  );
  const projectStatusState = new Map<number, StatusDefinition[]>(
    Object.entries(options.projectStatuses ?? {}).map(([projectId, statuses]) => [
      Number(projectId),
      clone(statuses),
    ]),
  );
  const personalColumnState = clone(options.personalColumns ?? defaultColumns());
  const personalStatusState = clone(options.personalStatuses ?? personalStatuses());

  state.projects = ensureProjectCounts(state.projects, state.tasks);
  state.tasks = hydrateSubTasks(setProjectNames(state.tasks, state.projects));

  await page.route('**/users/current', async (route) => {
    await json(route, currentUser);
  });

  await page.route('**/users/current/nav', async (route) => {
    await json(route, { navItems });
  });

  await page.route('**/task-tracker/**', async (route) => {
    const method = route.request().method();
    const pathname = getPathname(route);

    if (pathname === '/task-tracker/projects' && method === 'GET') {
      state.projects = ensureProjectCounts(state.projects, state.tasks);
      await json(route, clone(state.projects));
      return;
    }

    if (pathname === '/task-tracker/projects' && method === 'POST') {
      const payload = route.request().postDataJSON() as CreateProjectPayload;
      state.createProjectPayloads.push(payload);

      const nextId = getNextId(state.projects.map((project) => project.id));
      const createdProject: TaskTrackerProject = {
        completedTaskCount: 0,
        createdBy: currentUser.name,
        createdUtc: 1739836800000,
        currentUserRole: 'Admin',
        description: payload.description,
        id: nextId,
        members: [
          {
            createdUtc: 1739836800000,
            id: nextId,
            role: 'Admin',
            user: currentUserInfo,
          },
        ],
        name: payload.name,
        subTaskAssigneesEnabled: payload.subTaskAssigneesEnabled,
        subTasksEnabled: payload.subTasksEnabled,
        tags: [],
        taskCount: 0,
      };

      state.projects = ensureProjectCounts([createdProject, ...state.projects], state.tasks);
      projectColumnState.set(createdProject.id, clone(defaultColumns()));
      projectStatusState.set(createdProject.id, clone(projectStatuses(createdProject.id)));

      await json(route, clone(createdProject), 201);
      return;
    }

    if (pathname === '/task-tracker/tasks' && method === 'GET') {
      state.tasks = hydrateSubTasks(setProjectNames(state.tasks, state.projects));
      await json(route, clone(state.tasks));
      return;
    }

    if (pathname === '/task-tracker/tasks' && method === 'POST') {
      const payload = route.request().postDataJSON() as CreateTaskPayload;
      state.createTaskPayloads.push(payload);
      state.tasks = createTask(state.tasks, payload, state.projects);
      state.projects = ensureProjectCounts(state.projects, state.tasks);

      const createdTask = state.tasks.find((task) => task.id === Math.max(...state.tasks.map((task) => task.id)));
      await json(route, clone(createdTask), 201);
      return;
    }

    if (pathname === '/task-tracker/tasks/reorder' && method === 'PUT') {
      const payload = route.request().postDataJSON() as ReorderTasksPayload;
      state.reorderTaskPayloads.push(payload);
      state.tasks = reorderTasks(state.tasks, payload);

      const updatedTasks = payload.taskOrders
        .map((order) => state.tasks.find((task) => task.id === order.taskId))
        .filter((task): task is TaskTrackerTask => !!task);
      await json(route, clone(updatedTasks));
      return;
    }

    if (pathname === '/task-tracker/settings' && method === 'GET') {
      await json(route, clone(state.settings));
      return;
    }

    if (pathname === '/task-tracker/settings' && method === 'PUT') {
      const payload = route.request().postDataJSON() as UserSettings;
      state.updateSettingsPayloads.push(payload);
      state.settings = { ...payload };
      await json(route, clone(state.settings));
      return;
    }

    if (pathname === '/task-tracker/personal/task-list-columns' && method === 'GET') {
      await json(route, { columns: clone(personalColumnState) });
      return;
    }

    if (pathname === '/task-tracker/personal/task-list-columns' && method === 'PUT') {
      const payload = route.request().postDataJSON() as { columns: TaskListColumnViewModel[] };
      personalColumnState.splice(0, personalColumnState.length, ...clone(payload.columns));
      await json(route, { columns: clone(personalColumnState) });
      return;
    }

    if (pathname === '/task-tracker/personal/task-list-columns/reset' && method === 'POST') {
      personalColumnState.splice(0, personalColumnState.length, ...clone(defaultColumns()));
      await json(route, { columns: clone(personalColumnState) });
      return;
    }

    if (pathname === '/task-tracker/custom-fields/personal' && method === 'GET') {
      await json(route, []);
      return;
    }

    if (pathname === '/task-tracker/statuses/personal' && method === 'GET') {
      await json(route, clone(personalStatusState));
      return;
    }

    if (pathname === '/task-tracker/templates' && method === 'GET') {
      await json(route, clone(state.templates));
      return;
    }

    if (pathname === '/task-tracker/vision/hierarchy' && method === 'GET') {
      await json(route, [
        {
          employeeNumber: '1000',
          firstName: 'Playwright',
          hierarchyLevel: 0,
          homeCompany: 'Atwell',
          lastName: 'User',
          supervisorEmployeeNumber: '1000',
          supervisorFirstName: 'Playwright',
          supervisorLastName: 'User',
        },
      ]);
      return;
    }

    const projectTaskMatch = pathname.match(/^\/task-tracker\/projects\/(\d+)\/tasks$/);
    if (projectTaskMatch && method === 'GET') {
      const projectId = Number(projectTaskMatch[1]);
      state.tasks = hydrateSubTasks(setProjectNames(state.tasks, state.projects));
      await json(route, {
        tasks: clone(state.tasks.filter((task) => task.projectId === projectId)),
        visibleColumns: clone(projectColumnState.get(projectId) ?? defaultColumns()),
      });
      return;
    }

    const projectColumnsMatch = pathname.match(/^\/task-tracker\/projects\/(\d+)\/task-list-columns$/);
    if (projectColumnsMatch && method === 'GET') {
      const projectId = Number(projectColumnsMatch[1]);
      await json(route, {
        columns: clone(projectColumnState.get(projectId) ?? defaultColumns()),
      });
      return;
    }

    if (projectColumnsMatch && method === 'PUT') {
      const projectId = Number(projectColumnsMatch[1]);
      const payload = route.request().postDataJSON() as { columns: TaskListColumnViewModel[] };
      projectColumnState.set(projectId, clone(payload.columns));
      await json(route, { columns: clone(payload.columns) });
      return;
    }

    const projectColumnResetMatch = pathname.match(
      /^\/task-tracker\/projects\/(\d+)\/task-list-columns\/reset$/,
    );
    if (projectColumnResetMatch && method === 'POST') {
      const projectId = Number(projectColumnResetMatch[1]);
      const columns = clone(defaultColumns());
      projectColumnState.set(projectId, columns);
      await json(route, { columns });
      return;
    }

    const projectStatusesMatch = pathname.match(/^\/task-tracker\/projects\/(\d+)\/statuses$/);
    if (projectStatusesMatch && method === 'GET') {
      const projectId = Number(projectStatusesMatch[1]);
      await json(route, clone(projectStatusState.get(projectId) ?? projectStatuses(projectId)));
      return;
    }

    const projectCustomFieldsMatch = pathname.match(/^\/task-tracker\/projects\/(\d+)\/custom-fields$/);
    if (projectCustomFieldsMatch && method === 'GET') {
      await json(route, []);
      return;
    }

    const projectMatch = pathname.match(/^\/task-tracker\/projects\/(\d+)$/);
    if (projectMatch && method === 'GET') {
      const projectId = Number(projectMatch[1]);
      state.projects = ensureProjectCounts(state.projects, state.tasks);
      const project = state.projects.find((candidate) => candidate.id === projectId);
      await json(route, clone(project));
      return;
    }

    if (projectMatch && method === 'PUT') {
      const projectId = Number(projectMatch[1]);
      const payload = route.request().postDataJSON() as UpdateProjectPayload;
      state.updateProjectPayloads.push({ payload, projectId });
      state.projects = ensureProjectCounts(
        state.projects.map((project) =>
          project.id === projectId ? { ...project, ...payload } : project,
        ),
        state.tasks,
      );
      state.tasks = setProjectNames(state.tasks, state.projects);

      const updatedProject = state.projects.find((project) => project.id === projectId);
      await json(route, clone(updatedProject));
      return;
    }

    const projectNotificationSettingsMatch = pathname.match(
      /^\/task-tracker\/projects\/(\d+)\/notification-settings$/,
    );
    if (projectNotificationSettingsMatch && method === 'GET') {
      const projectId = Number(projectNotificationSettingsMatch[1]);
      await json(route, clone(state.projectNotificationSettings[projectId] ?? {
        taskAssignmentEmailEnabled: true,
      }));
      return;
    }

    if (projectNotificationSettingsMatch && method === 'PUT') {
      const projectId = Number(projectNotificationSettingsMatch[1]);
      const payload = route.request().postDataJSON() as ProjectNotificationSettings;
      state.updateProjectNotificationSettingsPayloads.push({ payload, projectId });
      state.projectNotificationSettings[projectId] = clone(payload);
      await json(route, clone(payload));
      return;
    }

    const taskMatch = pathname.match(/^\/task-tracker\/tasks\/(\d+)$/);
    if (taskMatch && method === 'PUT') {
      const taskId = Number(taskMatch[1]);
      const payload = route.request().postDataJSON() as UpdateTaskPayload;
      state.updateTaskPayloads.push({ payload, taskId });
      state.tasks = updateTaskState(state.tasks, taskId, payload, state.projects);
      state.projects = ensureProjectCounts(state.projects, state.tasks);

      const updatedTask = state.tasks.find((task) => task.id === taskId);
      await json(route, clone(updatedTask));
      return;
    }

    if (taskMatch && method === 'DELETE') {
      const taskId = Number(taskMatch[1]);
      state.tasks = hydrateSubTasks(state.tasks.filter((task) => task.id !== taskId));
      state.projects = ensureProjectCounts(state.projects, state.tasks);
      await route.fulfill({
        body: '',
        contentType: 'application/json',
        status: 204,
      });
      return;
    }

    const completeTaskMatch = pathname.match(/^\/task-tracker\/tasks\/(\d+)\/complete$/);
    if (completeTaskMatch && method === 'POST') {
      const taskId = Number(completeTaskMatch[1]);
      state.completeTaskIds.push(taskId);
      state.tasks = completeTask(state.tasks, taskId);
      state.projects = ensureProjectCounts(state.projects, state.tasks);
      const updatedTask = state.tasks.find((task) => task.id === taskId);
      await json(route, clone(updatedTask));
      return;
    }

    const uncompleteTaskMatch = pathname.match(/^\/task-tracker\/tasks\/(\d+)\/uncomplete$/);
    if (uncompleteTaskMatch && method === 'POST') {
      const taskId = Number(uncompleteTaskMatch[1]);
      const task = state.tasks.find((candidate) => candidate.id === taskId);
      const statuses = task?.projectId
        ? (projectStatusState.get(task.projectId) ?? projectStatuses(task.projectId))
        : personalStatusState;
      state.uncompleteTaskIds.push(taskId);
      state.tasks = uncompleteTask(state.tasks, taskId, statuses);
      state.projects = ensureProjectCounts(state.projects, state.tasks);
      const updatedTask = state.tasks.find((candidate) => candidate.id === taskId);
      await json(route, clone(updatedTask));
      return;
    }

    const commentsMatch = pathname.match(/^\/task-tracker\/tasks\/(\d+)\/comments(?:\/\d+)?$/);
    if (commentsMatch && method === 'GET') {
      await json(route, []);
      return;
    }

    if (commentsMatch && (method === 'POST' || method === 'PUT' || method === 'DELETE')) {
      await json(route, {
        author: currentUserInfo,
        content: '',
        createdAtUtc: 1739836800000,
        id: 1,
        isDeleted: false,
        taskId: Number(commentsMatch[1]),
      });
      return;
    }

    const historyMatch = pathname.match(/^\/task-tracker\/tasks\/(\d+)\/history$/);
    if (historyMatch && method === 'GET') {
      await json(route, []);
      return;
    }

    await route.fallback();
  });

  await page.route('**/hubs/main/negotiate*', async (route) => {
    await json(route, {
      availableTransports: [
        {
          transferFormats: ['Text', 'Binary'],
          transport: 'LongPolling',
        },
      ],
      connectionId: 'playwright-connection',
      connectionToken: 'playwright-token',
      negotiateVersion: 1,
    });
  });

  await page.route('**/hubs/main**', async (route) => {
    const method = route.request().method();

    if (method === 'GET') {
      await route.fulfill({
        body: '',
        contentType: 'text/plain; charset=utf-8',
        status: 200,
      });
      return;
    }

    if (method === 'POST') {
      await route.fulfill({
        body: '{}',
        contentType: 'application/json',
        status: 202,
      });
      return;
    }

    if (method === 'DELETE') {
      await route.fulfill({
        body: '',
        contentType: 'text/plain; charset=utf-8',
        status: 202,
      });
      return;
    }

    await route.fallback();
  });

  return state;
}
