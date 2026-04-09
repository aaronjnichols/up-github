import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';

import { ClientLog } from 'app/services/logging/viewmodels';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { EMPTY, Observable, catchError, from, of } from 'rxjs';

type BreakingErrorCategory = 'chunk-load' | 'http' | 'runtime';

export type BreakingErrorInput = {
  category: BreakingErrorCategory;
  data?: Record<string, unknown>;
  error?: unknown;
  message: string;
  source: string;
  transport?: 'http' | 'keepalive';
};

type DedupeState = {
  lastEmittedAt: number;
  suppressedCount: number;
};

@Injectable({
  providedIn: 'root',
})
export class LoggingService {
  private readonly applicationInsightsService = inject(ApplicationInsightsService);
  private readonly dedupeStates = new Map<string, DedupeState>();
  private readonly dedupeWindowMs = 60_000;
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);

  log(log: ClientLog): Observable<null> {
    this.applicationInsightsService.trackLog(log);
    return of(null);
  }

  logBreakingError(input: BreakingErrorInput): Observable<unknown> {
    const snapshot = this.telemetryContextService.getSnapshot();
    const fingerprint = this.getFingerprint(input, snapshot);
    const now = Date.now();
    const normalizedRoute = this.resolveNormalizedRoute(
      input.data?.['normalizedRoute'],
      snapshot.normalizedRoute,
    );
    const dedupeState = this.dedupeStates.get(fingerprint);
    const suppressedDuplicateCount =
      dedupeState && now - dedupeState.lastEmittedAt <= this.dedupeWindowMs
        ? dedupeState.suppressedCount + 1
        : (dedupeState?.suppressedCount ?? 0);

    const data = {
      breadcrumbs: this.telemetryContextService.getBreadcrumbs(),
      category: input.category,
      displayName: snapshot.displayName,
      environmentName: environment.environmentName ?? 'production',
      feature: snapshot.feature,
      isBreaking: true,
      operationName: snapshot.operationName,
      sessionId: snapshot.sessionId,
      source: input.source,
      suppressedDuplicateCount,
      telemetryHealthEvents: this.telemetryContextService.getTelemetryHealthEvents(),
      timestampUtc: now,
      traceId: snapshot.traceId,
      userId: snapshot.userId,
      ...input.data,
      normalizedRoute,
      error: this.normalizeError(input.error),
    };

    this.applicationInsightsService.trackBreakingError(input.message, input.error, data);

    if (dedupeState && now - dedupeState.lastEmittedAt <= this.dedupeWindowMs) {
      dedupeState.suppressedCount += 1;
      return of(null);
    }

    this.dedupeStates.set(fingerprint, {
      lastEmittedAt: now,
      suppressedCount: 0,
    });

    return this.postBreakingError(
      {
        data,
        level: 'error',
        message: input.message,
      },
      input.transport,
    ).pipe(catchError(() => EMPTY));
  }

  private postBreakingError(
    body: {
      data: Record<string, unknown>;
      level: 'error';
      message: string;
    },
    transport: BreakingErrorInput['transport'],
  ): Observable<unknown> {
    if (transport === 'keepalive' && typeof fetch === 'function') {
      return from(
        fetch(`${environment.apiUrl}/logs`, {
          body: JSON.stringify(body),
          credentials: 'include',
          headers: {
            'Content-Type': 'application/json',
          },
          keepalive: true,
          method: 'POST',
        }).then(() => null),
      );
    }

    return this.http.post(`${environment.apiUrl}/logs`, body);
  }

  private getFingerprint(
    input: BreakingErrorInput,
    snapshot: ReturnType<TelemetryContextService['getSnapshot']>,
  ): string {
    const errorCode = input.data?.['errorCode'];
    const status = input.data?.['status'];
    return [
      input.category,
      snapshot.normalizedRoute,
      snapshot.operationName,
      typeof errorCode === 'string' ? errorCode : '',
      typeof status === 'number' ? String(status) : '',
      input.message,
    ].join('|');
  }

  private normalizeError(error: unknown): Record<string, unknown> | undefined {
    if (!error) {
      return undefined;
    }

    if (error instanceof Error) {
      return {
        message: error.message,
        name: error.name,
        stack: error.stack,
      };
    }

    if (typeof error === 'string') {
      return {
        message: error,
      };
    }

    try {
      return {
        message: JSON.stringify(error),
      };
    } catch {
      return {
        message: String(error),
      };
    }
  }

  private resolveNormalizedRoute(route: unknown, fallbackRoute: string): string {
    if (typeof route !== 'string') {
      return fallbackRoute;
    }

    const normalizedRoute = route.trim();
    return normalizedRoute.length > 0 ? normalizedRoute : fallbackRoute;
  }
}
