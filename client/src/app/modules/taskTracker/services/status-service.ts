import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import { StatusDefinition } from '../viewmodels/task';

@Injectable({ providedIn: 'root' })
export class StatusService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker`;

  getProjectStatuses(projectId: number): Observable<StatusDefinition[]> {
    return this.http.get<StatusDefinition[]>(`${this.baseUrl}/projects/${projectId}/statuses`);
  }

  getPersonalStatuses(): Observable<StatusDefinition[]> {
    return this.http.get<StatusDefinition[]>(`${this.baseUrl}/statuses/personal`);
  }

  createStatus(request: {
    projectId?: number;
    name: string;
    color: string;
  }): Observable<StatusDefinition> {
    return this.http.post<StatusDefinition>(`${this.baseUrl}/statuses`, request);
  }

  updateStatus(id: number, request: { name: string; color: string }): Observable<StatusDefinition> {
    return this.http.put<StatusDefinition>(`${this.baseUrl}/statuses/${id}`, request);
  }

  deleteStatus(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/statuses/${id}`);
  }

  reorderProjectStatuses(projectId: number, statusIds: number[]): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/projects/${projectId}/statuses/reorder`, {
      statusIds,
    });
  }

  reorderPersonalStatuses(statusIds: number[]): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/statuses/personal/reorder`, { statusIds });
  }
}
