import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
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
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly baseUrl = `${environment.apiUrl}/support/articles`;

  getPublished(): Observable<SupportArticleListDto[]> {
    this.telemetryContextService.setOperationContext('Support.Article.LoadPublished', 'support');
    return this.http.get<SupportArticleListDto[]>(this.baseUrl);
  }

  getBySlug(slug: string): Observable<SupportArticleDetailDto> {
    this.telemetryContextService.setOperationContext('Support.Article.LoadBySlug', 'support');
    return this.http.get<SupportArticleDetailDto>(`${this.baseUrl}/slug/${slug}`);
  }

  getAll(): Observable<SupportArticleListDto[]> {
    this.telemetryContextService.setOperationContext('Support.Article.LoadAll', 'support');
    return this.http.get<SupportArticleListDto[]>(`${this.baseUrl}/all`);
  }

  getById(id: number): Observable<SupportArticleDetailDto> {
    this.telemetryContextService.setOperationContext('Support.Article.LoadById', 'support');
    return this.http.get<SupportArticleDetailDto>(`${this.baseUrl}/${id}`);
  }

  create(request: SupportArticleCreateRequest): Observable<SupportArticleDetailDto> {
    this.telemetryContextService.setOperationContext('Support.Article.Create', 'support');
    return this.http.post<SupportArticleDetailDto>(`${this.baseUrl}`, request);
  }

  update(id: number, request: SupportArticleUpdateRequest): Observable<SupportArticleDetailDto> {
    this.telemetryContextService.setOperationContext('Support.Article.Save', 'support');
    return this.http.put<SupportArticleDetailDto>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: number): Observable<void> {
    this.telemetryContextService.setOperationContext('Support.Article.Delete', 'support');
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
