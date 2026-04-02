import { inject, Injectable } from '@angular/core';
import {
  ApplicationInsights,
  ITelemetryItem,
  SeverityLevel,
} from '@microsoft/applicationinsights-web';
import { ClientLog } from 'app/services/logging/viewmodels';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';

export type OperationResultTelemetry = {
  durationMs: number;
  errorCode?: string;
  feature: string;
  operationName: string;
  retryCount: number;
  success: boolean;
};

@Injectable({
  providedIn: 'root',
})
export class ApplicationInsightsService {
  private readonly appInsightsConnectionStringMissingErrorCode =
    'ClientTelemetry.AppInsightsConnectionStringMissing';
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly reportedTelemetryHealthEventKeys = new Set<string>();

  private appInsights?: ApplicationInsights;
  private appInsightsConfigMissingNotificationSent = false;
  private initialized = false;

  initialize(): void {
    if (this.initialized) {
      return;
    }

    this.initialized = true;
    if (!environment.applicationInsightsConnectionString?.trim()) {
      if (this.isDevelopmentEnvironment()) {
        return;
      }
      this.notifyMissingConnectionString();
      return;
    }

    this.appInsights = new ApplicationInsights({
      config: {
        autoTrackPageVisitTime: true,
        connectionString: environment.applicationInsightsConnectionString,
        disableAjaxTracking: false,
        disableFetchTracking: false,
        enableCorsCorrelation: true,
        enableUnhandledPromiseRejectionTracking: true,
      },
    });

    this.appInsights.loadAppInsights();
    this.appInsights.addTelemetryInitializer((item: ITelemetryItem) => this.enrichTelemetry(item));
    this.flushTelemetryHealthEvents();
  }

  private notifyMissingConnectionString(): void {
    if (this.appInsightsConfigMissingNotificationSent) {
      return;
    }

    this.appInsightsConfigMissingNotificationSent = true;
    const snapshot = this.telemetryContextService.getSnapshot();
    const timestampUtc = Date.now();
    this.telemetryContextService.recordAction(
      'system',
      'Application Insights not initialized: missing connection string',
    );

    if (typeof fetch !== 'function') {
      return;
    }

    void fetch(`${environment.apiUrl}/logs`, {
      body: JSON.stringify({
        data: {
          category: 'runtime',
          displayName: snapshot.displayName,
          environmentName: environment.environmentName ?? 'production',
          errorCode: this.appInsightsConnectionStringMissingErrorCode,
          feature: snapshot.feature,
          isBreaking: true,
          normalizedRoute: snapshot.normalizedRoute,
          operationName: snapshot.operationName,
          sessionId: snapshot.sessionId,
          source: 'application-insights-service',
          timestampUtc,
          traceId: snapshot.traceId,
          userId: snapshot.userId,
        },
        level: 'error',
        message:
          'Application Insights connection string missing; App Insights frontend telemetry not initialized.',
      }),
      credentials: 'include',
      headers: {
        'Content-Type': 'application/json',
      },
      keepalive: true,
      method: 'POST',
    }).catch(() => undefined);
  }

  setAuthenticatedUser(userId?: string, displayName?: string): void {
    this.telemetryContextService.setUserContext(userId, displayName);

    if (!this.appInsights || !userId) {
      return;
    }

    this.appInsights.setAuthenticatedUserContext(userId, undefined, true);
  }

  trackBreakingError(message: string, error: unknown, properties: Record<string, unknown>): void {
    this.initialize();

    if (!this.appInsights) {
      return;
    }

    this.flushTelemetryHealthEvents();
    this.appInsights.trackException({
      exception: this.toError(error, message),
      properties,
      severityLevel: SeverityLevel.Error,
    });
  }

  trackLog(log: ClientLog): void {
    this.initialize();

    if (!this.appInsights) {
      return;
    }

    this.flushTelemetryHealthEvents();
    const properties = this.asProperties(log.data);

    if (log.level === 'error') {
      this.appInsights.trackException({
        exception: new Error(log.message),
        properties,
        severityLevel: SeverityLevel.Error,
      });
      return;
    }

    this.appInsights.trackTrace({
      message: log.message,
      properties,
      severityLevel: this.toSeverityLevel(log.level),
    });
  }

  trackLongTaskAggregate(properties: Record<string, unknown>): void {
    this.trackEvent('long-task-aggregate', properties);
  }

  trackLongTaskRaw(properties: Record<string, unknown>): void {
    this.trackEvent('long-task-raw', properties);
  }

  trackMetric(name: string, value: number, properties?: Record<string, unknown>): void {
    this.initialize();

    if (!this.appInsights) {
      return;
    }

    this.flushTelemetryHealthEvents();
    this.appInsights.trackMetric({ average: value, name }, this.asProperties(properties));
  }

  trackOperationResult(result: OperationResultTelemetry): void {
    this.trackEvent('operation-result', result);
  }

  trackPageView(route: string): void {
    this.initialize();

    if (!this.appInsights) {
      return;
    }

    this.flushTelemetryHealthEvents();
    this.appInsights.trackPageView({
      name: route,
      properties: this.asProperties({ route }),
      uri: window.location.href,
    });
  }

  trackEvent(name: string, properties?: Record<string, unknown>): void {
    this.initialize();
    if (!this.appInsights) {
      return;
    }

    this.flushTelemetryHealthEvents();
    this.appInsights.trackEvent({ name }, this.asProperties(properties));
  }

  private asProperties(data: unknown): Record<string, unknown> {
    if (!data || typeof data !== 'object' || Array.isArray(data)) {
      return {};
    }

    return data as Record<string, unknown>;
  }

  private enrichTelemetry(item: ITelemetryItem): boolean {
    const snapshot = this.telemetryContextService.getSnapshot();
    const existingData = (item.data ?? {}) as Record<string, unknown>;

    item.data = {
      ...existingData,
      displayName: snapshot.displayName,
      environmentName: environment.environmentName ?? 'production',
      feature: snapshot.feature,
      normalizedRoute: snapshot.normalizedRoute,
      operationName: snapshot.operationName,
      sessionId: snapshot.sessionId,
      traceId: snapshot.traceId,
      userId: snapshot.userId,
    };

    return true;
  }

  private toError(error: unknown, fallbackMessage: string): Error {
    if (error instanceof Error) {
      return error;
    }

    if (typeof error === 'string') {
      return new Error(error);
    }

    try {
      return new Error(JSON.stringify(error));
    } catch {
      return new Error(fallbackMessage);
    }
  }

  private toSeverityLevel(level: ClientLog['level']): SeverityLevel {
    switch (level) {
      case 'debug':
        return SeverityLevel.Verbose;
      case 'info':
        return SeverityLevel.Information;
      case 'warn':
        return SeverityLevel.Warning;
      case 'error':
        return SeverityLevel.Error;
    }
  }

  private flushTelemetryHealthEvents(): void {
    if (!this.appInsights) {
      return;
    }

    const events = this.telemetryContextService.getTelemetryHealthEvents();
    for (const event of events) {
      const key = `${event.eventName}|${event.timestampUtc}`;
      if (this.reportedTelemetryHealthEventKeys.has(key)) {
        continue;
      }

      this.reportedTelemetryHealthEventKeys.add(key);
      this.appInsights.trackEvent({ name: event.eventName }, this.asProperties(event.properties));
    }

    while (this.reportedTelemetryHealthEventKeys.size > 100) {
      const oldestKey = this.reportedTelemetryHealthEventKeys.values().next().value;
      if (!oldestKey) {
        break;
      }
      this.reportedTelemetryHealthEventKeys.delete(oldestKey);
    }
  }

  private isDevelopmentEnvironment(): boolean {
    return (environment.environmentName ?? '').trim().toLowerCase() === 'development';
  }
}
