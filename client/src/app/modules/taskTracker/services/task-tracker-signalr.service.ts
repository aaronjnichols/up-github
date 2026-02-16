import { Injectable, signal } from '@angular/core';
import { BaseModuleSignalRService } from 'app/services/signalr/base-module-signalr.service';
import { PresenceTracker } from 'app/services/signalr/presence-tracker';
import { CustomFieldDefinition } from '../viewmodels/custom-field';
import { Project, Tag, Task } from '../viewmodels/task';
import { TaskListColumnViewModel } from '../viewmodels/task-list-column';

type UserJoinedEvent = {
  projectId: number;
  username: string;
  connectionId: string;
};

type UserLeftEvent = {
  projectId: number;
  username: string;
  connectionId: string;
};

type UserEditingEvent = {
  projectId: number;
  taskId: number;
  username: string;
  connectionId: string;
};

type TaskCreatedEvent = { projectId: number; task: Task; triggeredBy: string };
type TaskUpdatedEvent = { projectId: number; task: Task; triggeredBy: string };
type TaskDeletedEvent = { projectId: number; taskId: number; triggeredBy: string };

type ProjectUpdatedEvent = { project: Project; triggeredBy: string };
type ProjectDeletedEvent = { projectId: number; triggeredBy: string };
type ProjectAccessGrantedEvent = { project: Project; triggeredBy: string };
type ProjectAccessRevokedEvent = { projectId: number; triggeredBy: string };
type ProjectMemberAddedEvent = { projectId: number; project: Project; triggeredBy: string };
type ProjectMemberRemovedEvent = { projectId: number; project: Project; triggeredBy: string };
type ProjectMemberRoleUpdatedEvent = { projectId: number; project: Project; triggeredBy: string };

type TagCreatedEvent = { projectId: number; tag: Tag; triggeredBy: string };
type TagUpdatedEvent = { projectId: number; tag: Tag; triggeredBy: string };
type TagDeletedEvent = { projectId: number; tagId: number; triggeredBy: string };

type CustomFieldCreatedEvent = {
  projectId: number;
  customField: CustomFieldDefinition;
  triggeredBy: string;
};
type CustomFieldUpdatedEvent = {
  projectId: number;
  customField: CustomFieldDefinition;
  triggeredBy: string;
};
type CustomFieldDeletedEvent = {
  projectId: number;
  customFieldId: number;
  triggeredBy: string;
};
type CustomFieldOptionAddedEvent = {
  projectId: number;
  customFieldId: number;
  option: { id: number; customFieldDefinitionId: number; value: string; displayOrder: number };
  triggeredBy: string;
};
type CustomFieldOptionDeletedEvent = {
  projectId: number;
  customFieldId: number;
  optionId: number;
  triggeredBy: string;
};

type ColumnsUpdatedEvent = {
  projectId: number;
  columns: TaskListColumnViewModel[];
  triggeredBy: string;
};

export type DataEventCallbacks = {
  onTaskCreated: (event: TaskCreatedEvent) => void;
  onTaskUpdated: (event: TaskUpdatedEvent) => void;
  onTaskDeleted: (event: TaskDeletedEvent) => void;
  onProjectUpdated: (event: ProjectUpdatedEvent) => void;
  onProjectDeleted: (event: ProjectDeletedEvent) => void;
  onProjectAccessGranted: (event: ProjectAccessGrantedEvent) => void;
  onProjectAccessRevoked: (event: ProjectAccessRevokedEvent) => void;
  onProjectMemberAdded: (event: ProjectMemberAddedEvent) => void;
  onProjectMemberRemoved: (event: ProjectMemberRemovedEvent) => void;
  onProjectMemberRoleUpdated: (event: ProjectMemberRoleUpdatedEvent) => void;
  onTagCreated: (event: TagCreatedEvent) => void;
  onTagUpdated: (event: TagUpdatedEvent) => void;
  onTagDeleted: (event: TagDeletedEvent) => void;
  onCustomFieldCreated: (event: CustomFieldCreatedEvent) => void;
  onCustomFieldUpdated: (event: CustomFieldUpdatedEvent) => void;
  onCustomFieldDeleted: (event: CustomFieldDeletedEvent) => void;
  onCustomFieldOptionAdded: (event: CustomFieldOptionAddedEvent) => void;
  onCustomFieldOptionDeleted: (event: CustomFieldOptionDeletedEvent) => void;
  onColumnsUpdated: (event: ColumnsUpdatedEvent) => void;
};

@Injectable({ providedIn: 'root' })
export class TaskTrackerSignalRService extends BaseModuleSignalRService {
  protected override modulePrefix = 'TaskTracker';

  private currentProjectId: number | null = null;
  private joinedProjectIds = new Set<number>();
  private dataEventHandlersRegistered = false;

  readonly presence = new PresenceTracker<{ taskId: number }>();
  readonly taskBeingEdited = signal<{ taskId: number; username: string } | null>(null);

  async joinHome(): Promise<void> {
    await this.signalR.connect();
    await this.send('JoinHome');
  }

  async leaveHome(): Promise<void> {
    try {
      await this.send('LeaveHome');
    } catch {
      // ignore if disconnected
    }
  }

  async joinAllProjects(projectIds: number[]): Promise<void> {
    if (projectIds.length === 0) return;
    await this.signalR.connect();
    await this.send('JoinAllProjects', projectIds);
    for (const id of projectIds) {
      this.joinedProjectIds.add(id);
    }
  }

  async leaveAllProjects(): Promise<void> {
    const ids = Array.from(this.joinedProjectIds);
    if (ids.length === 0) return;
    try {
      await this.send('LeaveAllProjects', ids);
    } catch {
      // ignore if disconnected
    }
    this.joinedProjectIds.clear();
  }

  async joinProject(projectId: number): Promise<void> {
    this.currentProjectId = projectId;
    if (!this.joinedProjectIds.has(projectId)) {
      await this.joinGroup(projectId);
      this.joinedProjectIds.add(projectId);
    }
    this.setupPresenceEventHandlers();
  }

  async leaveProject(): Promise<void> {
    if (this.currentProjectId !== null) {
      this.currentProjectId = null;
      this.presence.users.set(new Map());
    }
  }

  async startEditingTask(taskId: number): Promise<void> {
    if (this.currentProjectId !== null) {
      await this.send('StartEditingTask', this.currentProjectId, taskId);
    }
  }

  async stopEditingTask(taskId: number): Promise<void> {
    if (this.currentProjectId !== null) {
      await this.send('StopEditingTask', this.currentProjectId, taskId);
    }
  }

  setupDataEventHandlers(callbacks: DataEventCallbacks): void {
    if (this.dataEventHandlersRegistered) {
      return;
    }

    this.on<TaskCreatedEvent>('TaskCreated', callbacks.onTaskCreated);
    this.on<TaskUpdatedEvent>('TaskUpdated', callbacks.onTaskUpdated);
    this.on<TaskDeletedEvent>('TaskDeleted', callbacks.onTaskDeleted);
    this.on<ProjectUpdatedEvent>('ProjectUpdated', callbacks.onProjectUpdated);
    this.on<ProjectDeletedEvent>('ProjectDeleted', callbacks.onProjectDeleted);
    this.on<ProjectAccessGrantedEvent>('ProjectAccessGranted', callbacks.onProjectAccessGranted);
    this.on<ProjectAccessRevokedEvent>('ProjectAccessRevoked', callbacks.onProjectAccessRevoked);
    this.on<ProjectMemberAddedEvent>('ProjectMemberAdded', callbacks.onProjectMemberAdded);
    this.on<ProjectMemberRemovedEvent>('ProjectMemberRemoved', callbacks.onProjectMemberRemoved);
    this.on<ProjectMemberRoleUpdatedEvent>(
      'ProjectMemberRoleUpdated',
      callbacks.onProjectMemberRoleUpdated,
    );
    this.on<TagCreatedEvent>('TagCreated', callbacks.onTagCreated);
    this.on<TagUpdatedEvent>('TagUpdated', callbacks.onTagUpdated);
    this.on<TagDeletedEvent>('TagDeleted', callbacks.onTagDeleted);
    this.on<CustomFieldCreatedEvent>('CustomFieldCreated', callbacks.onCustomFieldCreated);
    this.on<CustomFieldUpdatedEvent>('CustomFieldUpdated', callbacks.onCustomFieldUpdated);
    this.on<CustomFieldDeletedEvent>('CustomFieldDeleted', callbacks.onCustomFieldDeleted);
    this.on<CustomFieldOptionAddedEvent>(
      'CustomFieldOptionAdded',
      callbacks.onCustomFieldOptionAdded,
    );
    this.on<CustomFieldOptionDeletedEvent>(
      'CustomFieldOptionDeleted',
      callbacks.onCustomFieldOptionDeleted,
    );
    this.on<ColumnsUpdatedEvent>('ColumnsUpdated', callbacks.onColumnsUpdated);
    this.dataEventHandlersRegistered = true;
  }

  private setupPresenceEventHandlers(): void {
    this.on<UserJoinedEvent>('UserJoined', (data) => {
      this.presence.addUser(data.connectionId, data.username);
    });

    this.on<UserLeftEvent>('UserLeft', (data) => {
      this.presence.removeUser(data.connectionId);
    });

    this.on<UserEditingEvent>('UserStartedEditing', (data) => {
      this.presence.updateMetadata(data.connectionId, { taskId: data.taskId });
      this.taskBeingEdited.set({ taskId: data.taskId, username: data.username });
    });

    this.on<UserEditingEvent>('UserStoppedEditing', (data) => {
      this.presence.updateMetadata(data.connectionId, { taskId: 0 });
      this.taskBeingEdited.set(null);
    });
  }
}
