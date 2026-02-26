import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from 'environments/environment';
import { TaskComment } from '../viewmodels/task';
import { CommentService } from './comment-service';

describe('CommentService', () => {
  let service: CommentService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/task-tracker/tasks`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [CommentService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CommentService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should get comments for a task', () => {
    const mockComments: TaskComment[] = [
      {
        id: 1,
        taskId: 123,
        content: 'Test comment',
        createdAtUtc: Date.now(),
        isDeleted: false,
        author: { id: 'user1', displayName: 'User 1', email: 'user1@atwell.com' },
      },
    ];

    service.getComments(123).subscribe((comments) => {
      expect(comments).toEqual(mockComments);
    });

    const req = httpMock.expectOne(`${apiUrl}/123/comments`);
    expect(req.request.method).toBe('GET');
    req.flush(mockComments);
  });

  it('should create a comment', () => {
    const content = 'New comment';
    const savedComment: TaskComment = {
      id: 1,
      taskId: 123,
      content,
      createdAtUtc: Date.now(),
      isDeleted: false,
      author: { id: 'user1', displayName: 'User 1', email: 'user1@atwell.com' },
    };

    service.createComment(123, content).subscribe((comment) => {
      expect(comment).toEqual(savedComment);
    });

    const req = httpMock.expectOne(`${apiUrl}/123/comments`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ content });
    req.flush(savedComment);
  });

  it('should update a comment', () => {
    const content = 'Updated comment';
    const savedComment: TaskComment = {
      id: 1,
      taskId: 123,
      content,
      createdAtUtc: Date.now(),
      modifiedAtUtc: Date.now(),
      isDeleted: false,
      author: { id: 'user1', displayName: 'User 1', email: 'user1@atwell.com' },
    };

    service.updateComment(123, 1, content).subscribe((comment) => {
      expect(comment).toEqual(savedComment);
    });

    const req = httpMock.expectOne(`${apiUrl}/123/comments/1`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ content });
    req.flush(savedComment);
  });

  it('should delete a comment', () => {
    const deletedComment: TaskComment = {
      id: 1,
      taskId: 123,
      content: '',
      createdAtUtc: Date.now(),
      isDeleted: true,
      author: { id: 'user1', displayName: 'User 1', email: 'user1@atwell.com' },
      deletedByDisplayName: 'User 1',
    };

    service.deleteComment(123, 1).subscribe((comment) => {
      expect(comment).toEqual(deletedComment);
    });

    const req = httpMock.expectOne(`${apiUrl}/123/comments/1`);
    expect(req.request.method).toBe('DELETE');
    req.flush(deletedComment);
  });
});
