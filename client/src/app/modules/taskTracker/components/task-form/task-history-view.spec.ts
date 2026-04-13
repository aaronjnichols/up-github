import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TaskService } from '../../services/task-service';
import { Task } from '../../viewmodels/task';
import { TaskHistoryView } from './task-history-view';

type TaskHistoryViewTestApi = {
  toggleHistory: () => void;
  history: () => { id: number }[];
  getHistoryMessage: (history: {
    id: number;
    changeType:
      | 'Created'
      | 'Deleted'
      | 'Completed'
      | 'Uncompleted'
      | 'AddAssignee'
      | 'AddAttachment'
      | 'RemoveAttachment'
      | 'RemoveAssignee'
      | 'SetCustomField'
      | 'AddTag'
      | 'RemoveTag'
      | 'Reordered'
      | 'SetProperty';
    field?: string;
    oldValue?: string;
    newValue?: string;
    changedAtUtc: number;
    changedBy: {
      id: string;
      email: string;
      displayName: string;
      photoUrl?: string;
    };
  }) => string;
};

describe('TaskHistoryView', () => {
  let fixture: ComponentFixture<TaskHistoryView>;
  let taskService: {
    getTaskHistory: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    taskService = {
      getTaskHistory: vi.fn((taskId: number) =>
        of([
          {
            id: taskId,
            changeType: 'Created',
            changedAtUtc: Date.now(),
            changedBy: {
              id: 'user-1',
              email: 'owner@atwell.com',
              displayName: 'Owner User',
            },
          },
        ]),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [TaskHistoryView],
      providers: [
        provideZonelessChangeDetection(),
        { provide: TaskService, useValue: taskService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskHistoryView);
  });

  it('TaskHistoryView_ReloadsWhenExpandedTaskVersionChanges', () => {
    const component = fixture.componentInstance as unknown as TaskHistoryViewTestApi;
    fixture.componentRef.setInput('taskId', 1);
    fixture.componentRef.setInput('taskVersion', createTask(1, 'To Do'));
    fixture.detectChanges();

    component.toggleHistory();
    fixture.detectChanges();

    expect(taskService.getTaskHistory).toHaveBeenCalledTimes(1);
    fixture.componentRef.setInput('taskVersion', createTask(1, 'Completed'));
    fixture.detectChanges();

    expect(taskService.getTaskHistory).toHaveBeenCalledTimes(2);
  });

  it('TaskHistoryView_ClearsAndReloadsWhenTaskChanges', () => {
    const component = fixture.componentInstance as unknown as TaskHistoryViewTestApi;
    fixture.componentRef.setInput('taskId', 1);
    fixture.componentRef.setInput('taskVersion', createTask(1, 'To Do'));
    fixture.detectChanges();

    component.toggleHistory();
    fixture.detectChanges();

    fixture.componentRef.setInput('taskId', 2);
    fixture.componentRef.setInput('taskVersion', createTask(2, 'To Do'));
    fixture.detectChanges();

    expect(taskService.getTaskHistory).toHaveBeenCalledTimes(2);
    expect(taskService.getTaskHistory).toHaveBeenLastCalledWith(2);
    expect(component.history()[0].id).toBe(2);
  });

  it('TaskHistoryView_FormatsSourceParentAndAttachmentMessages', () => {
    const component = fixture.componentInstance as unknown as TaskHistoryViewTestApi;

    expect(
      component.getHistoryMessage({
        id: 1,
        changeType: 'Created',
        field: 'Source',
        newValue: 'MailboxImport:shared@atwell.com',
        changedAtUtc: Date.now(),
        changedBy: {
          id: 'user-1',
          email: 'owner@atwell.com',
          displayName: 'Owner User',
        },
      }),
    ).toBe('imported this task from mailbox shared@atwell.com');

    expect(
      component.getHistoryMessage({
        id: 2,
        changeType: 'SetProperty',
        field: 'ParentTaskId',
        oldValue: 'Parent A',
        newValue: 'Parent B',
        changedAtUtc: Date.now(),
        changedBy: {
          id: 'user-1',
          email: 'owner@atwell.com',
          displayName: 'Owner User',
        },
      }),
    ).toBe('moved this task from parent "Parent A" to "Parent B"');

    expect(
      component.getHistoryMessage({
        id: 3,
        changeType: 'AddAttachment',
        newValue: 'scope.pdf',
        changedAtUtc: Date.now(),
        changedBy: {
          id: 'user-1',
          email: 'owner@atwell.com',
          displayName: 'Owner User',
        },
      }),
    ).toBe('added attachment "scope.pdf"');

    expect(
      component.getHistoryMessage({
        id: 4,
        changeType: 'RemoveAttachment',
        oldValue: 'scope.pdf',
        changedAtUtc: Date.now(),
        changedBy: {
          id: 'user-1',
          email: 'owner@atwell.com',
          displayName: 'Owner User',
        },
      }),
    ).toBe('removed attachment "scope.pdf"');
  });

  it('TaskHistoryView_FormatsClearedCustomFieldWithoutEmptyQuotes', () => {
    const message = (
      fixture.componentInstance as unknown as TaskHistoryViewTestApi
    ).getHistoryMessage({
      id: 4,
      changeType: 'SetCustomField',
      field: 'Region',
      oldValue: 'West',
      newValue: '',
      changedAtUtc: Date.now(),
      changedBy: {
        id: 'user-1',
        email: 'owner@atwell.com',
        displayName: 'Owner User',
      },
    });

    expect(message).toBe('cleared custom field Region (was "West")');
  });
});

function createTask(id: number, status: Task['status']): Task {
  return {
    id,
    title: `Task ${id}`,
    status,
    priority: 'Medium',
    assignees: [],
    tags: [],
    owner: {
      id: 'user-1',
      email: 'owner@atwell.com',
      displayName: 'Owner User',
    },
    createdUtc: Date.now(),
    createdBy: 'Owner User',
  };
}
