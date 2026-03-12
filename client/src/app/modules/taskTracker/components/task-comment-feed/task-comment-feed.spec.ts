import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { UserViewModel } from 'app/services/current-user/viewmodels/user-viewmodel';
import { of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CommentService } from '../../services/comment-service';
import {
  CommentCreatedEvent,
  DataEventCallbacks,
  TaskTrackerSignalRService,
} from '../../services/task-tracker-signalr.service';
import { TaskComment } from '../../viewmodels/task';
import { TaskCommentFeed } from './task-comment-feed';

describe('TaskCommentFeed', () => {
  let fixture: ComponentFixture<TaskCommentFeed>;
  let component: TaskCommentFeed;
  let onCommentCreatedHandler: ((event: CommentCreatedEvent) => void) | undefined;

  const comments: TaskComment[] = [
    {
      id: 1,
      taskId: 10,
      author: { id: 'user-1', email: 'user1@atwell.com', displayName: 'User 1' },
      content: 'older',
      createdAtUtc: 1700000000000,
      isDeleted: false,
    },
    {
      id: 2,
      taskId: 10,
      author: { id: 'user-2', email: 'user2@atwell.com', displayName: 'User 2' },
      content: 'newer',
      createdAtUtc: 1700001000000,
      isDeleted: false,
    },
  ];
  const commentsForTask11: TaskComment[] = [
    {
      id: 11,
      taskId: 11,
      author: { id: 'user-4', email: 'user4@atwell.com', displayName: 'User 4' },
      content: 'task 11 comment',
      createdAtUtc: 1700003000000,
      isDeleted: false,
    },
  ];

  const user: UserViewModel = {
    id: 'user-1',
    name: 'User 1',
    claims: [],
  };

  const commentServiceMock = {
    getComments: vi.fn((taskId: number) => {
      if (taskId === 11) {
        return of(commentsForTask11);
      }
      return of(comments);
    }),
    createComment: vi.fn(() => of(undefined)),
    updateComment: vi.fn(() => of(undefined)),
    deleteComment: vi.fn(() => of(undefined)),
  };

  const currentUserServiceMock = {
    getUser: vi.fn(() => of(user)),
  };

  const signalRServiceMock = {
    setupDataEventHandlers: vi.fn((handlers: Partial<DataEventCallbacks>) => {
      onCommentCreatedHandler = handlers.onCommentCreated;
      return vi.fn();
    }),
  };

  beforeEach(async () => {
    onCommentCreatedHandler = undefined;
    commentServiceMock.getComments.mockImplementation((taskId: number) => {
      if (taskId === 11) {
        return of(commentsForTask11);
      }
      return of(comments);
    });

    TestBed.overrideComponent(TaskCommentFeed, {
      set: { template: '' },
    });

    await TestBed.configureTestingModule({
      imports: [TaskCommentFeed],
      providers: [
        provideZonelessChangeDetection(),
        { provide: CommentService, useValue: commentServiceMock },
        { provide: CurrentUserService, useValue: currentUserServiceMock },
        { provide: TaskTrackerSignalRService, useValue: signalRServiceMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskCommentFeed);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('taskId', 10);
    fixture.detectChanges();
  });

  it('should sort comments by newest first after loading', () => {
    const ids = component['sortedComments']().map((comment) => comment.id);
    expect(ids).toEqual([2, 1]);
  });

  it('should keep newest first when a new comment arrives', () => {
    onCommentCreatedHandler?.({
      projectId: 5,
      taskId: 10,
      triggeredBy: 'user-3',
      comment: {
        id: 3,
        taskId: 10,
        author: { id: 'user-3', email: 'user3@atwell.com', displayName: 'User 3' },
        content: 'newest',
        createdAtUtc: 1700002000000,
        isDeleted: false,
      },
    });

    const ids = component['sortedComments']().map((comment) => comment.id);
    expect(ids).toEqual([3, 2, 1]);
  });

  it('should not allow editing comments authored by other users', () => {
    component['startEditing'](comments[1]);

    expect(component['editingCommentId']()).toBeNull();
  });

  it('should not call updateComment when saving another users comment', () => {
    component['editCommentContent'].set('Updated content');

    component['saveEdit'](comments[1]);

    expect(commentServiceMock.updateComment).not.toHaveBeenCalled();
  });

  it('should treat comment as mine when runtime email field matches author email', () => {
    component['currentUser'] = {
      ...user,
      id: 'different-id',
      email: 'user1@atwell.com',
    } as UserViewModel;

    expect(component['isMyComment'](comments[0])).toBe(true);
  });

  it('should not treat comment as mine when only display name matches', () => {
    component['currentUser'] = {
      ...user,
      id: 'different-id',
      name: 'User 1',
    };

    expect(component['isMyComment'](comments[0])).toBe(false);
  });

  it('should not treat comment as mine when only the account alias matches', () => {
    component['currentUser'] = {
      ...user,
      id: 'different-id',
      name: 'ATWELL\\user1',
    };

    expect(component['isMyComment'](comments[0])).toBe(false);
  });

  it('should reload comments when taskId input changes', () => {
    fixture.componentRef.setInput('taskId', 11);
    fixture.detectChanges();

    expect(commentServiceMock.getComments).toHaveBeenCalledWith(11);
    expect(component['comments']()).toEqual(commentsForTask11);
  });
});
