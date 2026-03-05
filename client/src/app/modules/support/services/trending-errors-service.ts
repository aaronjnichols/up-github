import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import { TrendingIssueDto } from '../models/trending-issue.model';

export type RecentApplicationInsightsErrorDto = {
  timestamp: string;
  source: string;
  errorCode: string | null;
  operationName: string | null;
  exceptionType: string | null;
  message: string | null;
  username: string | null;
};

export type RecentBreakingClientLogDto = {
  id: number;
  timestampUtc: number;
  logLevel: string;
  logMessage: string;
  userName: string | null;
  source: string | null;
};

export type RecentPageUsageEventDto = {
  timestamp: string;
  eventName: string;
  username: string | null;
  page: string | null;
  operationId: string | null;
  sessionId: string | null;
};

export type RecentDiagnosticsDto = {
  applicationInsightsErrors: RecentApplicationInsightsErrorDto[];
  pageUsageEvents: RecentPageUsageEventDto[];
};

export type TrendingAnalysisResult = {
  issuesFound: number;
  snapshotsCreated: number;
  oldSnapshotsDeleted: number;
  capturedAt: string;
};

@Injectable({
  providedIn: 'root',
})
export class TrendingErrorsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/support/trending`;

  getTrending(): Observable<TrendingIssueDto[]> {
    return this.http.get<TrendingIssueDto[]>(this.baseUrl, {});
  }

  getMostRecentApplicationInsightsErrors(): Observable<RecentApplicationInsightsErrorDto[]> {
    return this.http.get<RecentApplicationInsightsErrorDto[]>(
      `${this.baseUrl}/recent-errors/app-insights`,
    );
  }

  getMostRecentBreakingLogs(): Observable<RecentBreakingClientLogDto[]> {
    return this.http.get<RecentBreakingClientLogDto[]>(
      `${this.baseUrl}/recent-errors/breaking-logs`,
    );
  }

  getMostRecentPageUsageEvents(): Observable<RecentPageUsageEventDto[]> {
    return this.http.get<RecentPageUsageEventDto[]>(`${this.baseUrl}/recent-events/page-usage`, {});
  }

  getMostRecentDiagnostics(): Observable<RecentDiagnosticsDto> {
    return this.http.get<RecentDiagnosticsDto>(`${this.baseUrl}/recent/diagnostics`, {});
  }

  analyzeTrending(): Observable<TrendingAnalysisResult> {
    return this.http.post<TrendingAnalysisResult>(`${this.baseUrl}/analyze`, {});
  }
}
