import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from 'environments/environment';
import { Project, Task } from '../viewmodels/task';
import { TaskListWithMetadata } from '../viewmodels/task-list-column';
import { ProjectService } from './project-service';

describe('ProjectService', () => {
  let service: ProjectService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/task-tracker/projects`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [ProjectService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ProjectService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should get my projects', () => {
    const mockProjects: Project[] = [{ id: 1, name: 'Test Project' } as Project];

    service.getMyProjects().subscribe((projects) => {
      expect(projects).toEqual(mockProjects);
    });

    const req = httpMock.expectOne(apiUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockProjects);
  });

  it('should get project tasks', () => {
    const mockTasks: Task[] = [
      {
        id: 1,
        title: 'Project Task',
        status: 'To Do',
        priority: 'Medium',
        assignees: [],
        tags: [],
        owner: { id: 'u', email: 'e', displayName: 'd' },
        createdUtc: Date.now(),
        createdBy: 'user',
        customFieldValues: [],
      } as Task,
    ];

    const response: TaskListWithMetadata = {
      visibleColumns: [],
      tasks: mockTasks,
    };

    service.getProjectTasks(1).subscribe((tasks) => {
      expect(tasks.tasks).toEqual(mockTasks);
    });

    const req = httpMock.expectOne(`${apiUrl}/1/tasks`);
    expect(req.request.method).toBe('GET');
    req.flush(response);
  });

  it('should add a member', () => {
    const member = {
      user: {
        id: 'user-1',
        email: 'test@example.com',
        displayName: 'Test User',
      },
      role: 'Member',
    };

    service.addMember(1, member).subscribe();

    const req = httpMock.expectOne(`${apiUrl}/1/members`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(member);
    req.flush(null);
  });
});
