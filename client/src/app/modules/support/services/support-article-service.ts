import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import {
  SupportArticleCreateRequest,
  SupportArticleDetailDto,
  SupportArticleListDto,
  SupportArticleUpdateRequest,
} from '../models/support-article.model';

@Injectable({
  providedIn: 'root',
})
export class SupportArticleService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/support/articles`;

  getPublished(): Observable<SupportArticleListDto[]> {
    return this.http.get<SupportArticleListDto[]>(this.baseUrl);
  }

  getBySlug(slug: string): Observable<SupportArticleDetailDto> {
    return this.http.get<SupportArticleDetailDto>(`${this.baseUrl}/slug/${slug}`);
  }

  getAll(): Observable<SupportArticleListDto[]> {
    return this.http.get<SupportArticleListDto[]>(`${this.baseUrl}/all`);
  }

  getById(id: number): Observable<SupportArticleDetailDto> {
    return this.http.get<SupportArticleDetailDto>(`${this.baseUrl}/${id}`);
  }

  create(request: SupportArticleCreateRequest): Observable<SupportArticleDetailDto> {
    return this.http.post<SupportArticleDetailDto>(`${this.baseUrl}`, request);
  }

  update(id: number, request: SupportArticleUpdateRequest): Observable<SupportArticleDetailDto> {
    return this.http.put<SupportArticleDetailDto>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
