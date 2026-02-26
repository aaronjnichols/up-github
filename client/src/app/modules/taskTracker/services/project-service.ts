import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable, map } from 'rxjs';
import { fixProjectPhotoUrls, fixTaskPhotoUrls } from '../utils/photo-utils';
import { Project } from '../viewmodels/task';
import { TaskListWithMetadata } from '../viewmodels/task-list-column';

@Injectable({ providedIn: 'root' })
export class ProjectService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/projects`;

  getMyProjects(): Observable<Project[]> {
    return this.http
      .get<Project[]>(this.baseUrl)
      .pipe(map((projects) => projects.map((p) => fixProjectPhotoUrls(p))));
  }

  getProject(id: number): Observable<Project> {
    return this.http.get<Project>(`${this.baseUrl}/${id}`).pipe(map((p) => fixProjectPhotoUrls(p)));
  }

  createProject(project: Partial<Project>): Observable<Project> {
    return this.http.post<Project>(this.baseUrl, project).pipe(map((p) => fixProjectPhotoUrls(p)));
  }

  updateProject(id: number, project: Partial<Project>): Observable<Project> {
    return this.http
      .put<Project>(`${this.baseUrl}/${id}`, project)
      .pipe(map((p) => fixProjectPhotoUrls(p)));
  }

  deleteProject(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  getProjectTasks(projectId: number): Observable<TaskListWithMetadata> {
    return this.http.get<TaskListWithMetadata>(`${this.baseUrl}/${projectId}/tasks`).pipe(
      map((response) => ({
        visibleColumns: response.visibleColumns,
        tasks: response.tasks.map((t) => fixTaskPhotoUrls(t)),
      })),
    );
  }

  addMember(
    projectId: number,
    member: {
      user: { id: string; email: string; displayName: string };
      role: string;
    },
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${projectId}/members`, member);
  }

  updateMemberRole(projectId: number, email: string, role: string): Observable<void> {
    return this.http.put<void>(
      `${this.baseUrl}/${projectId}/members/${encodeURIComponent(email)}`,
      `"${role}"`,
      {
        headers: { 'Content-Type': 'application/json' },
      },
    );
  }

  removeMember(projectId: number, email: string): Observable<void> {
    return this.http.delete<void>(
      `${this.baseUrl}/${projectId}/members/${encodeURIComponent(email)}`,
    );
  }

  reorderProjects(projectIds: number[]): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/reorder`, projectIds);
  }
}
