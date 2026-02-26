import { Injectable, signal } from '@angular/core';
import { BaseModuleSignalRService } from 'app/services/signalr/base-module-signalr.service';
import { PresenceTracker } from 'app/services/signalr/presence-tracker';
import { CustomFieldDefinition } from '../viewmodels/custom-field';
import { Project, Tag, Task, TaskComment } from '../viewmodels/task';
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

export type CommentCreatedEvent = {
  projectId?: number;
  taskId: number;
  comment: TaskComment;
  triggeredBy: string;
};
export type CommentUpdatedEvent = {
  projectId?: number;
  taskId: number;
  comment: TaskComment;
  triggeredBy: string;
};
export type CommentDeletedEvent = {
  projectId?: number;
  taskId: number;
  comment: TaskComment;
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
  onCommentCreated: (event: CommentCreatedEvent) => void;
  onCommentUpdated: (event: CommentUpdatedEvent) => void;
  onCommentDeleted: (event: CommentDeletedEvent) => void;
};

@Injectable({ providedIn: 'root' })
export class TaskTrackerSignalRService extends BaseModuleSignalRService {
  protected override modulePrefix = 'TaskTracker';

  private currentProjectId: number | null = null;
  private joinedProjectIds = new Set<number>();
  private dataEventCallbacks = new Set<Partial<DataEventCallbacks>>();
  private dataEventsRegistered = false;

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

  setupDataEventHandlers(callbacks: Partial<DataEventCallbacks>): () => void {
    this.dataEventCallbacks.add(callbacks);
    this.ensureDataEventsRegistered();
    return () => this.dataEventCallbacks.delete(callbacks);
  }

  private ensureDataEventsRegistered(): void {
    if (this.dataEventsRegistered) {
      return;
    }

    this.on<TaskCreatedEvent>('TaskCreated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onTaskCreated?.(event)),
    );
    this.on<TaskUpdatedEvent>('TaskUpdated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onTaskUpdated?.(event)),
    );
    this.on<TaskDeletedEvent>('TaskDeleted', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onTaskDeleted?.(event)),
    );
    this.on<ProjectUpdatedEvent>('ProjectUpdated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onProjectUpdated?.(event)),
    );
    this.on<ProjectDeletedEvent>('ProjectDeleted', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onProjectDeleted?.(event)),
    );
    this.on<ProjectAccessGrantedEvent>('ProjectAccessGranted', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onProjectAccessGranted?.(event)),
    );
    this.on<ProjectAccessRevokedEvent>('ProjectAccessRevoked', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onProjectAccessRevoked?.(event)),
    );
    this.on<ProjectMemberAddedEvent>('ProjectMemberAdded', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onProjectMemberAdded?.(event)),
    );
    this.on<ProjectMemberRemovedEvent>('ProjectMemberRemoved', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onProjectMemberRemoved?.(event)),
    );
    this.on<ProjectMemberRoleUpdatedEvent>('ProjectMemberRoleUpdated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onProjectMemberRoleUpdated?.(event)),
    );
    this.on<TagCreatedEvent>('TagCreated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onTagCreated?.(event)),
    );
    this.on<TagUpdatedEvent>('TagUpdated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onTagUpdated?.(event)),
    );
    this.on<TagDeletedEvent>('TagDeleted', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onTagDeleted?.(event)),
    );
    this.on<CustomFieldCreatedEvent>('CustomFieldCreated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCustomFieldCreated?.(event)),
    );
    this.on<CustomFieldUpdatedEvent>('CustomFieldUpdated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCustomFieldUpdated?.(event)),
    );
    this.on<CustomFieldDeletedEvent>('CustomFieldDeleted', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCustomFieldDeleted?.(event)),
    );
    this.on<CustomFieldOptionAddedEvent>('CustomFieldOptionAdded', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCustomFieldOptionAdded?.(event)),
    );
    this.on<CustomFieldOptionDeletedEvent>('CustomFieldOptionDeleted', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCustomFieldOptionDeleted?.(event)),
    );
    this.on<ColumnsUpdatedEvent>('ColumnsUpdated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onColumnsUpdated?.(event)),
    );
    this.on<CommentCreatedEvent>('CommentCreated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCommentCreated?.(event)),
    );
    this.on<CommentUpdatedEvent>('CommentUpdated', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCommentUpdated?.(event)),
    );
    this.on<CommentDeletedEvent>('CommentDeleted', (event) =>
      this.dataEventCallbacks.forEach((c) => c.onCommentDeleted?.(event)),
    );

    this.dataEventsRegistered = true;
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
