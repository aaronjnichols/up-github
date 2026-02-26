import { TestBed } from '@angular/core/testing';
import { ToastService } from 'app/components/toast/toast.service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { Task } from '../viewmodels/task';
import { CustomFieldService } from './custom-field-service';
import { ProjectService } from './project-service';
import { TaskTrackerStore } from './store';
import { TagService } from './tag-service';
import { TaskListColumnService } from './task-list-column.service';
import { TaskService } from './task-service';
import { TaskTrackerSignalRService } from './task-tracker-signalr.service';
import { TemplateService } from './template-service';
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
  const taskServiceMock = {
    updateTask: vi.fn(),
  };

  beforeEach(() => {
    MockBroadcastChannel.channels = [];
    vi.stubGlobal('BroadcastChannel', MockBroadcastChannel);
    TestBed.configureTestingModule({
      providers: [
        TaskTrackerStore,
        { provide: TaskService, useValue: taskServiceMock },
        { provide: ProjectService, useValue: {} },
        { provide: TagService, useValue: {} },
        { provide: CustomFieldService, useValue: {} },
        { provide: TaskListColumnService, useValue: {} },
        { provide: TemplateService, useValue: {} },
        { provide: TaskTrackerSignalRService, useValue: {} },
        { provide: VisionService, useValue: {} },
        { provide: ToastService, useValue: {} },
      ],
    });

    store = TestBed.inject(TaskTrackerStore);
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
