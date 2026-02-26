import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable, map } from 'rxjs';
import { fixCommentPhotoUrls } from '../utils/photo-utils';
import { TaskComment } from '../viewmodels/task';

@Injectable({ providedIn: 'root' })
export class CommentService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/tasks`;

  getComments(taskId: number): Observable<TaskComment[]> {
    return this.http
      .get<TaskComment[]>(`${this.baseUrl}/${taskId}/comments`)
      .pipe(map((comments) => comments.map((c) => fixCommentPhotoUrls(c))));
  }

  createComment(taskId: number, content: string): Observable<TaskComment> {
    return this.http
      .post<TaskComment>(`${this.baseUrl}/${taskId}/comments`, { content })
      .pipe(map((c) => fixCommentPhotoUrls(c)));
  }

  updateComment(taskId: number, commentId: number, content: string): Observable<TaskComment> {
    return this.http
      .put<TaskComment>(`${this.baseUrl}/${taskId}/comments/${commentId}`, { content })
      .pipe(map((c) => fixCommentPhotoUrls(c)));
  }

  deleteComment(taskId: number, commentId: number): Observable<TaskComment> {
    return this.http
      .delete<TaskComment>(`${this.baseUrl}/${taskId}/comments/${commentId}`)
      .pipe(map((c) => fixCommentPhotoUrls(c)));
  }
}
