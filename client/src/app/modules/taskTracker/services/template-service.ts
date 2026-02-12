import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable, map } from 'rxjs';
import { fixTemplatePhotoUrls } from '../utils/photo-utils';
import { Project, ProjectTemplate, UserInfo } from '../viewmodels/task';

@Injectable({ providedIn: 'root' })
export class TemplateService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/templates`;

  getTemplates(): Observable<ProjectTemplate[]> {
    return this.http
      .get<ProjectTemplate[]>(this.baseUrl)
      .pipe(map((templates) => templates.map((t) => fixTemplatePhotoUrls(t))));
  }

  getTemplate(id: number): Observable<ProjectTemplate> {
    return this.http
      .get<ProjectTemplate>(`${this.baseUrl}/${id}`)
      .pipe(map((t) => fixTemplatePhotoUrls(t)));
  }

  createTemplateFromProject(
    projectId: number,
    name: string,
    description?: string,
    taskIds?: number[],
  ): Observable<ProjectTemplate> {
    return this.http
      .post<ProjectTemplate>(`${this.baseUrl}/from-project`, {
        projectId,
        name,
        description,
        taskIds,
      })
      .pipe(map((t) => fixTemplatePhotoUrls(t)));
  }

  updateTemplate(id: number, template: Partial<ProjectTemplate>): Observable<ProjectTemplate> {
    return this.http
      .put<ProjectTemplate>(`${this.baseUrl}/${id}`, template)
      .pipe(map((t) => fixTemplatePhotoUrls(t)));
  }

  applyTemplate(templateId: number, name: string, description?: string): Observable<Project> {
    return this.http.post<Project>(`${this.baseUrl}/${templateId}/apply`, null, {
      params: { name, description: description ?? '' },
    });
  }

  deleteTemplate(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  addMember(templateId: number, member: { user: UserInfo; role: string }): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${templateId}/members`, member);
  }

  updateMemberRole(templateId: number, email: string, role: string): Observable<void> {
    return this.http.put<void>(
      `${this.baseUrl}/${templateId}/members/${encodeURIComponent(email)}`,
      `"${role}"`,
      {
        headers: { 'Content-Type': 'application/json' },
      },
    );
  }

  removeMember(templateId: number, email: string): Observable<void> {
    return this.http.delete<void>(
      `${this.baseUrl}/${templateId}/members/${encodeURIComponent(email)}`,
    );
  }
}
