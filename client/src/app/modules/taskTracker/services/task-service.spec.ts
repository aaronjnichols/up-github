import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from 'environments/environment';
import { Task, TaskAttachment } from '../viewmodels/task';
import { TeamTasksWithMetadata } from '../viewmodels/task-list-column';
import { TaskService } from './task-service';

describe('TaskService', () => {
  let service: TaskService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/task-tracker/tasks`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [TaskService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(TaskService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should get my tasks', () => {
    const mockTasks: Task[] = [{ id: 1, title: 'Test Task' } as Task];

    service.getMyTasks().subscribe((tasks) => {
      expect(tasks).toEqual(mockTasks);
    });

    const req = httpMock.expectOne(apiUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockTasks);
  });

  it('should get my team tasks', () => {
    const mockResponse: TeamTasksWithMetadata = {
      visibleColumns: [],
      teamMembers: [],
      tasks: [{ id: 1, title: 'Team Task' } as Task],
    };

    service.getMyTeamTasks().subscribe((response) => {
      expect(response).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(`${apiUrl}/team`);
    expect(req.request.method).toBe('GET');
    req.flush(mockResponse);
  });

  it('should create a task', () => {
    const newTask: Partial<Task> = { title: 'New Task' };
    const savedTask: Task = { id: 1, title: 'New Task' } as Task;

    service.createTask(newTask).subscribe((task) => {
      expect(task).toEqual(savedTask);
    });

    const req = httpMock.expectOne(apiUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(newTask);
    req.flush(savedTask);
  });

  it('should update a task', () => {
    const updatedTask: Partial<Task> = { title: 'Updated Task' };
    const savedTask: Task = { id: 1, title: 'Updated Task' } as Task;

    service.updateTask(1, updatedTask).subscribe((task) => {
      expect(task).toEqual(savedTask);
    });

    const req = httpMock.expectOne(`${apiUrl}/1`);
    expect(req.request.method).toBe('PUT');
    req.flush(savedTask);
  });

  it('should delete a task', () => {
    service.deleteTask(1).subscribe();

    const req = httpMock.expectOne(`${apiUrl}/1`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });

  it('should complete a task', () => {
    const completedTask: Task = { id: 1, title: 'Done', status: 'Completed' } as Task;

    service.completeTask(1).subscribe((task) => {
      expect(task).toEqual(completedTask);
    });

    const req = httpMock.expectOne(`${apiUrl}/1/complete`);
    expect(req.request.method).toBe('POST');
    req.flush(completedTask);
  });

  it('should get task attachments', () => {
    const attachments: TaskAttachment[] = [
      {
        id: 5,
        uniqueId: 'guid-1',
        fileName: 'scope.pdf',
        contentType: 'application/pdf',
        azureUri: 'https://storage.example.com/scope.pdf',
      },
    ];

    service.getTaskAttachments(1).subscribe((result) => {
      expect(result).toEqual(attachments);
    });

    const req = httpMock.expectOne(`${apiUrl}/1/attachments`);
    expect(req.request.method).toBe('GET');
    req.flush(attachments);
  });

  it('should upload a task attachment', () => {
    const file = new File(['hello'], 'scope.pdf', { type: 'application/pdf' });
    const attachments: TaskAttachment[] = [
      {
        id: 5,
        uniqueId: 'guid-1',
        fileName: 'scope.pdf',
        contentType: 'application/pdf',
        azureUri: 'https://storage.example.com/scope.pdf',
      },
    ];

    service.uploadTaskAttachment(1, file).subscribe((result) => {
      expect(result).toEqual(attachments);
    });

    const req = httpMock.expectOne(`${apiUrl}/1/attachments`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    expect(req.request.body.get('file')).toBe(file);
    req.flush(attachments);
  });

  it('should delete a task attachment', () => {
    const attachments: TaskAttachment[] = [];

    service.deleteTaskAttachment(1, 5).subscribe((result) => {
      expect(result).toEqual(attachments);
    });

    const req = httpMock.expectOne(`${apiUrl}/1/attachments/5`);
    expect(req.request.method).toBe('DELETE');
    req.flush(attachments);
  });
});
