import { Injectable, signal } from '@angular/core';
import { BaseModuleSignalRService } from 'app/services/signalr/base-module-signalr.service';
import { PresenceTracker } from 'app/services/signalr/presence-tracker';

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

@Injectable({ providedIn: 'root' })
export class TaskTrackerSignalRService extends BaseModuleSignalRService {
  protected override modulePrefix = 'TaskTracker';

  private currentProjectId: number | null = null;

  readonly presence = new PresenceTracker<{ taskId: number }>();
  readonly taskBeingEdited = signal<{ taskId: number; username: string } | null>(null);

  async joinProject(projectId: number): Promise<void> {
    this.currentProjectId = projectId;
    await this.joinGroup(projectId);
    this.setupEventHandlers();
  }

  async leaveProject(): Promise<void> {
    if (this.currentProjectId !== null) {
      await this.leaveGroup(this.currentProjectId);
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

  private setupEventHandlers(): void {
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
