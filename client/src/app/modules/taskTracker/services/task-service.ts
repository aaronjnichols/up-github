import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable, map } from 'rxjs';
import { fixTaskPhotoUrls, fixUserPhotoUrls } from '../utils/photo-utils';
import { Task, TaskAttachment, TaskHistory } from '../viewmodels/task';
import { TeamTasksWithMetadata } from '../viewmodels/task-list-column';

@Injectable({ providedIn: 'root' })
export class TaskService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/tasks`;

  getMyTasks(): Observable<Task[]> {
    return this.http
      .get<Task[]>(this.baseUrl)
      .pipe(map((tasks) => tasks.map((t) => fixTaskPhotoUrls(t))));
  }

  getMyTeamTasks(): Observable<TeamTasksWithMetadata> {
    return this.http.get<TeamTasksWithMetadata>(`${this.baseUrl}/team`).pipe(
      map((response) => ({
        visibleColumns: response.visibleColumns,
        teamMembers: response.teamMembers,
        tasks: response.tasks.map((t) => fixTaskPhotoUrls(t)),
      })),
    );
  }

  getTask(id: number): Observable<Task> {
    return this.http.get<Task>(`${this.baseUrl}/${id}`).pipe(map((t) => fixTaskPhotoUrls(t)));
  }

  getTaskAttachments(id: number): Observable<TaskAttachment[]> {
    return this.http.get<TaskAttachment[]>(`${this.baseUrl}/${id}/attachments`);
  }

  createTask(task: Partial<Task>): Observable<Task> {
    return this.http.post<Task>(this.baseUrl, task).pipe(map((t) => fixTaskPhotoUrls(t)));
  }

  updateTask(id: number, task: Partial<Task>): Observable<Task> {
    return this.http.put<Task>(`${this.baseUrl}/${id}`, task).pipe(map((t) => fixTaskPhotoUrls(t)));
  }

  deleteTask(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  uploadTaskAttachment(id: number, file: File): Observable<TaskAttachment[]> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<TaskAttachment[]>(`${this.baseUrl}/${id}/attachments`, formData);
  }

  deleteTaskAttachment(id: number, attachmentId: number): Observable<TaskAttachment[]> {
    return this.http.delete<TaskAttachment[]>(`${this.baseUrl}/${id}/attachments/${attachmentId}`);
  }

  completeTask(id: number): Observable<Task> {
    return this.http
      .post<Task>(`${this.baseUrl}/${id}/complete`, {})
      .pipe(map((t) => fixTaskPhotoUrls(t)));
  }

  uncompleteTask(id: number): Observable<Task> {
    return this.http
      .post<Task>(`${this.baseUrl}/${id}/uncomplete`, {})
      .pipe(map((t) => fixTaskPhotoUrls(t)));
  }

  addAssignees(
    taskId: number,
    assignees: { id: string; email: string; displayName: string }[],
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${taskId}/assignees`, assignees);
  }

  removeAssignee(taskId: number, email: string): Observable<void> {
    return this.http.delete<void>(
      `${this.baseUrl}/${taskId}/assignees/${encodeURIComponent(email)}`,
    );
  }

  getTaskHistory(taskId: number): Observable<TaskHistory[]> {
    return this.http.get<TaskHistory[]>(`${this.baseUrl}/${taskId}/history`).pipe(
      map((history) =>
        history.map((h) => ({
          ...h,
          changedBy: fixUserPhotoUrls(h.changedBy),
        })),
      ),
    );
  }

  reorderTask(taskId: number, orderIndex: number): Observable<Task> {
    return this.http
      .put<Task>(`${this.baseUrl}/${taskId}/reorder`, { OrderIndex: orderIndex })
      .pipe(map((t) => fixTaskPhotoUrls(t)));
  }

  reorderTasks(
    taskOrders: { taskId: number; orderIndex: number }[],
    movedTaskId?: number,
  ): Observable<Task[]> {
    return this.http
      .put<Task[]>(`${this.baseUrl}/reorder`, { taskOrders, movedTaskId })
      .pipe(map((tasks) => tasks.map((t) => fixTaskPhotoUrls(t))));
  }
}
