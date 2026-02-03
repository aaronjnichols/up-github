import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable, map } from 'rxjs';
import { fixTagPhotoUrls } from '../utils/photo-utils';
import { Tag } from '../viewmodels/task';

@Injectable({
  providedIn: 'root',
})
export class TagService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker`;

  getMyTags(): Observable<Tag[]> {
    return this.http
      .get<Tag[]>(`${this.baseUrl}/tags/my`)
      .pipe(map((tags) => tags.map((t) => fixTagPhotoUrls(t))));
  }

  getProjectTags(projectId: number): Observable<Tag[]> {
    return this.http
      .get<Tag[]>(`${this.baseUrl}/tags/project/${projectId}`)
      .pipe(map((tags) => tags.map((t) => fixTagPhotoUrls(t))));
  }

  createTag(tag: Partial<Tag>): Observable<Tag> {
    return this.http.post<Tag>(`${this.baseUrl}/tags`, tag).pipe(map((t) => fixTagPhotoUrls(t)));
  }

  updateTag(id: number, tag: Partial<Tag>): Observable<Tag> {
    return this.http
      .put<Tag>(`${this.baseUrl}/tags/${id}`, tag)
      .pipe(map((t) => fixTagPhotoUrls(t)));
  }

  deleteTag(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/tags/${id}`);
  }
}
