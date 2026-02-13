import { computed, Injectable, signal } from '@angular/core';
import { BaseModuleSignalRService } from 'app/services/signalr/base-module-signalr.service';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';

export type RemoteUser = {
  username: string;
  connectionId: string;
  cursor?: { x: number; y: number };
};

type UserJoinedEvent = {
  boardId: number;
  username: string;
  connectionId: string;
};

type UserLeftEvent = {
  boardId: number;
  username: string;
  connectionId: string;
};

type CursorMovedEvent = {
  boardId: number;
  username: string;
  connectionId: string;
  x: number;
  y: number;
};

type ElementUpdatedEvent = {
  boardId: number;
  element: WhiteboardElement;
};

type ElementAddedEvent = {
  boardId: number;
  element: WhiteboardElement;
};

type ElementDeletedEvent = {
  boardId: number;
  elementId: string;
};

@Injectable({ providedIn: 'root' })
export class WhiteboardSignalRService extends BaseModuleSignalRService {
  protected override modulePrefix = 'Whiteboard';
  private readonly elementPersistenceDebounceMs = 500;

  private currentBoardId: number | null = null;
  private readonly pendingElementUpdates = new Map<string, WhiteboardElement>();
  private elementPersistenceTimer: ReturnType<typeof setTimeout> | null = null;

  readonly remoteUsers = signal<Map<string, RemoteUser>>(new Map());
  readonly remoteUserList = computed(() => Array.from(this.remoteUsers().values()));

  readonly elementUpdated = signal<WhiteboardElement | null>(null);
  readonly elementAdded = signal<WhiteboardElement | null>(null);
  readonly elementDeleted = signal<string | null>(null);
  readonly viewportUpdated = signal<string | null>(null);
  readonly nameUpdated = signal<{ boardId: number; name: string } | null>(null);

  async joinBoard(boardId: number): Promise<void> {
    this.currentBoardId = boardId;
    await this.joinGroup(boardId);
    this.setupEventHandlers();
  }

  async leaveBoard(): Promise<void> {
    this.flushPendingElementUpdates();
    if (this.currentBoardId !== null) {
      await this.leaveGroup(this.currentBoardId);
      this.currentBoardId = null;
      this.remoteUsers.set(new Map());
    }
    this.pendingElementUpdates.clear();
    if (this.elementPersistenceTimer !== null) {
      clearTimeout(this.elementPersistenceTimer);
      this.elementPersistenceTimer = null;
    }
  }

  async sendElementUpdate(element: WhiteboardElement): Promise<void> {
    if (this.currentBoardId !== null) {
      await this.send('UpdateElement', this.currentBoardId, element);
    }
  }

  sendElementUpdateRealtime(element: WhiteboardElement): void {
    if (this.currentBoardId !== null) {
      void this.send('UpdateElementRealtime', this.currentBoardId, element);
    }
  }

  queueElementUpdateForPersistence(element: WhiteboardElement): void {
    this.pendingElementUpdates.set(element.id, element);
    this.scheduleElementPersistence();
  }

  flushPendingElementUpdates(): void {
    if (this.elementPersistenceTimer !== null) {
      clearTimeout(this.elementPersistenceTimer);
      this.elementPersistenceTimer = null;
    }
    void this.persistQueuedElementUpdates();
  }

  async sendElementAdd(element: WhiteboardElement): Promise<void> {
    if (this.currentBoardId !== null) {
      await this.send('AddElement', this.currentBoardId, element);
    }
  }

  async sendElementDelete(elementId: string): Promise<void> {
    if (this.currentBoardId !== null) {
      await this.send('DeleteElement', this.currentBoardId, elementId);
    }
  }

  async sendCursorUpdate(x: number, y: number): Promise<void> {
    if (this.currentBoardId !== null) {
      await this.send('UpdateCursor', this.currentBoardId, x, y);
    }
  }

  async sendViewportUpdate(viewportJson: string): Promise<void> {
    if (this.currentBoardId !== null) {
      await this.send('UpdateViewport', this.currentBoardId, viewportJson);
    }
  }

  async sendNameUpdate(name: string): Promise<void> {
    if (this.currentBoardId !== null) {
      await this.send('UpdateName', this.currentBoardId, name);
    }
  }

  resetNameUpdated(): void {
    this.nameUpdated.set(null);
  }

  private scheduleElementPersistence(): void {
    if (this.elementPersistenceTimer !== null) {
      return;
    }

    this.elementPersistenceTimer = setTimeout(() => {
      this.elementPersistenceTimer = null;
      void this.persistQueuedElementUpdates();
    }, this.elementPersistenceDebounceMs);
  }

  private async persistQueuedElementUpdates(): Promise<void> {
    if (this.currentBoardId === null || this.pendingElementUpdates.size === 0) {
      return;
    }

    const boardId = this.currentBoardId;
    const elements = Array.from(this.pendingElementUpdates.values());
    this.pendingElementUpdates.clear();

    try {
      await this.send('UpdateElements', boardId, elements);
    } catch {
      elements.forEach((element) => {
        this.pendingElementUpdates.set(element.id, element);
      });
      this.scheduleElementPersistence();
    }
  }

  private setupEventHandlers(): void {
    this.on<UserJoinedEvent>('UserJoined', (data) => {
      this.remoteUsers.update((users) => {
        const newUsers = new Map(users);
        newUsers.set(data.connectionId, {
          username: data.username,
          connectionId: data.connectionId,
        });
        return newUsers;
      });
    });

    this.on<UserLeftEvent>('UserLeft', (data) => {
      this.remoteUsers.update((users) => {
        const newUsers = new Map(users);
        newUsers.delete(data.connectionId);
        return newUsers;
      });
    });

    this.on<CursorMovedEvent>('CursorMoved', (data) => {
      this.remoteUsers.update((users) => {
        const newUsers = new Map(users);
        const user = newUsers.get(data.connectionId);
        if (user) {
          newUsers.set(data.connectionId, {
            ...user,
            cursor: { x: data.x, y: data.y },
          });
        } else {
          newUsers.set(data.connectionId, {
            username: data.username,
            connectionId: data.connectionId,
            cursor: { x: data.x, y: data.y },
          });
        }
        return newUsers;
      });
    });

    this.on<ElementUpdatedEvent>('ElementUpdated', (data) => {
      this.elementUpdated.set(data.element);
    });

    this.on<ElementAddedEvent>('ElementAdded', (data) => {
      this.elementAdded.set(data.element);
    });

    this.on<ElementDeletedEvent>('ElementDeleted', (data) => {
      this.elementDeleted.set(data.elementId);
    });

    this.on<{ boardId: number; viewportJson: string }>('ViewportUpdated', (data) => {
      this.viewportUpdated.set(data.viewportJson);
    });

    this.on<{ boardId: number; name: string }>('NameUpdated', (data) => {
      this.nameUpdated.set(data);
    });
  }
}
