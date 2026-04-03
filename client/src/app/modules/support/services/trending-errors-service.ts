import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import { TrendingIssueDto } from '../models/trending-issue.model';

export type RecentApplicationInsightsErrorDto = {
  errorCode: string | null;
  feature: string | null;
  normalizedRoute: string | null;
  operationName: string | null;
  requestId: string | null;
  source: string;
  timestamp: string;
  traceId: string | null;
  exceptionType: string | null;
  message: string | null;
  userDisplay: string | null;
};

export type RecentBreakingClientLogDto = {
  category: 'http' | 'runtime' | 'chunk-load' | null;
  errorCode: string | null;
  feature: string | null;
  id: number;
  logMessage: string;
  logLevel: string;
  normalizedRoute: string | null;
  operationName: string | null;
  requestId: string | null;
  requestIdSource: string | null;
  source: string | null;
  timestampUtc: number;
  traceId: string | null;
  userId: string | null;
  userName: string | null;
};

export type RecentPageUsageEventDto = {
  timestamp: string;
  eventName: string;
  userDisplay: string | null;
  page: string | null;
  operationId: string | null;
  sessionId: string | null;
};

export type RecentDiagnosticsDto = {
  applicationInsightsErrors: RecentApplicationInsightsErrorDto[];
  breakingClientLogs: RecentBreakingClientLogDto[];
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
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly baseUrl = `${environment.apiUrl}/support/trending`;

  getTrending(): Observable<TrendingIssueDto[]> {
    this.telemetryContextService.setOperationContext('Support.Trending.Load', 'support');
    return this.http.get<TrendingIssueDto[]>(this.baseUrl, {});
  }

  getMostRecentApplicationInsightsErrors(): Observable<RecentApplicationInsightsErrorDto[]> {
    this.telemetryContextService.setOperationContext(
      'Support.Diagnostics.LoadApplicationInsightsErrors',
      'support',
    );
    return this.http.get<RecentApplicationInsightsErrorDto[]>(
      `${this.baseUrl}/recent-errors/app-insights`,
    );
  }

  getMostRecentBreakingLogs(): Observable<RecentBreakingClientLogDto[]> {
    this.telemetryContextService.setOperationContext(
      'Support.Diagnostics.LoadBreakingLogs',
      'support',
    );
    return this.http.get<RecentBreakingClientLogDto[]>(
      `${this.baseUrl}/recent-errors/breaking-logs`,
    );
  }

  getMostRecentPageUsageEvents(): Observable<RecentPageUsageEventDto[]> {
    this.telemetryContextService.setOperationContext(
      'Support.Diagnostics.LoadPageUsage',
      'support',
    );
    return this.http.get<RecentPageUsageEventDto[]>(`${this.baseUrl}/recent-events/page-usage`, {});
  }

  getMostRecentDiagnostics(): Observable<RecentDiagnosticsDto> {
    this.telemetryContextService.setOperationContext('Support.Diagnostics.LoadRecent', 'support');
    return this.http.get<RecentDiagnosticsDto>(`${this.baseUrl}/recent/diagnostics`, {});
  }

  analyzeTrending(): Observable<TrendingAnalysisResult> {
    this.telemetryContextService.setOperationContext('Support.Trending.Analyze', 'support');
    return this.http.post<TrendingAnalysisResult>(`${this.baseUrl}/analyze`, {});
  }
}
