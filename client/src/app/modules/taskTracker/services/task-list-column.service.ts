import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import {
  SaveTaskListColumnsRequest,
  TaskListColumnViewModel,
  TaskListColumnsResponse,
} from '../viewmodels/task-list-column';

@Injectable({ providedIn: 'root' })
export class TaskListColumnService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker`;

  getColumns(projectId: number): Observable<TaskListColumnsResponse> {
    return this.http.get<TaskListColumnsResponse>(
      `${this.baseUrl}/projects/${projectId}/task-list-columns`,
    );
  }

  saveColumns(
    projectId: number,
    columns: TaskListColumnViewModel[],
  ): Observable<TaskListColumnsResponse> {
    const request: SaveTaskListColumnsRequest = { columns };
    return this.http.put<TaskListColumnsResponse>(
      `${this.baseUrl}/projects/${projectId}/task-list-columns`,
      request,
    );
  }

  resetColumns(projectId: number): Observable<TaskListColumnsResponse> {
    return this.http.post<TaskListColumnsResponse>(
      `${this.baseUrl}/projects/${projectId}/task-list-columns/reset`,
      {},
    );
  }

  getPersonalColumns(): Observable<TaskListColumnsResponse> {
    return this.http.get<TaskListColumnsResponse>(`${this.baseUrl}/personal/task-list-columns`);
  }

  savePersonalColumns(columns: TaskListColumnViewModel[]): Observable<TaskListColumnsResponse> {
    const request: SaveTaskListColumnsRequest = { columns };
    return this.http.put<TaskListColumnsResponse>(
      `${this.baseUrl}/personal/task-list-columns`,
      request,
    );
  }

  resetPersonalColumns(): Observable<TaskListColumnsResponse> {
    return this.http.post<TaskListColumnsResponse>(
      `${this.baseUrl}/personal/task-list-columns/reset`,
      {},
    );
  }

  getTeamColumns(): Observable<TaskListColumnsResponse> {
    return this.http.get<TaskListColumnsResponse>(`${this.baseUrl}/team/task-list-columns`);
  }

  saveTeamColumns(columns: TaskListColumnViewModel[]): Observable<TaskListColumnsResponse> {
    const request: SaveTaskListColumnsRequest = { columns };
    return this.http.put<TaskListColumnsResponse>(
      `${this.baseUrl}/team/task-list-columns`,
      request,
    );
  }

  resetTeamColumns(): Observable<TaskListColumnsResponse> {
    return this.http.post<TaskListColumnsResponse>(
      `${this.baseUrl}/team/task-list-columns/reset`,
      {},
    );
  }
}
