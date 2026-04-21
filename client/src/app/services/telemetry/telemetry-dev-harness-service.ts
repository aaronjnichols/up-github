import { Injectable, inject } from '@angular/core';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { LoggingService } from 'app/services/logging/logging-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';

type BreakingCategory = 'chunk-load' | 'http' | 'runtime';

type BreakingLogInput = {
  category?: BreakingCategory;
  data?: Record<string, unknown>;
  errorCode?: string;
  message?: string;
  source?: string;
  status?: number;
};

type BreakingTestResult = {
  category: BreakingCategory;
  errorCode: string;
  message: string;
  queued: true;
  status?: number;
  timestampUtc: number;
};

type AppInsightsTestResult = {
  mode: 'preview' | 'sent';
  name?: string;
  properties: Record<string, unknown>;
  queued: true;
  timestampUtc: number;
  type: 'event' | 'trace';
};

type TelemetryTestHarness = {
  chunk: () => BreakingTestResult;
  event: () => AppInsightsTestResult;
  help: () => string;
  http413: () => BreakingTestResult;
  http500: () => BreakingTestResult;
  postBreakingLog: (input?: BreakingLogInput) => Promise<{ ok: boolean; status: number }>;
  runtime: () => BreakingTestResult;
  sendAppInsightsEvent: (
    name?: string,
    properties?: Record<string, unknown>,
    send?: boolean,
  ) => AppInsightsTestResult;
  sendAppInsightsTrace: (
    message?: string,
    data?: Record<string, unknown>,
    send?: boolean,
  ) => AppInsightsTestResult;
  sendBreakingChunkLoad: (errorCode?: string) => BreakingTestResult;
  sendBreakingHttp: (status?: number, errorCode?: string) => BreakingTestResult;
  sendBreakingRuntime: (errorCode?: string) => BreakingTestResult;
  trace: () => AppInsightsTestResult;
};

type TelemetryWindow = Window & {
  telemetryTest?: TelemetryTestHarness;
};

@Injectable({
  providedIn: 'root',
})
export class TelemetryDevHarnessService {
  private readonly applicationInsightsService = inject(ApplicationInsightsService);
  private readonly loggingService = inject(LoggingService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  initialize(): void {
    if (!this.isEnabled()) {
      return;
    }

    const globalWindow = window as TelemetryWindow;
    globalWindow.telemetryTest = {
      chunk: () => this.sendBreakingChunkLoad(),
      event: () => this.sendAppInsightsEvent(),
      help: () => this.helpText(),
      http413: () => this.sendBreakingHttp(413),
      http500: () => this.sendBreakingHttp(500),
      postBreakingLog: (input) => this.postBreakingLog(input),
      runtime: () => this.sendBreakingRuntime(),
      sendAppInsightsEvent: (name, properties, send) =>
        this.sendAppInsightsEvent(name, properties, send),
      sendAppInsightsTrace: (message, data, send) => this.sendAppInsightsTrace(message, data, send),
      sendBreakingChunkLoad: (errorCode) => this.sendBreakingChunkLoad(errorCode),
      sendBreakingHttp: (status, errorCode) => this.sendBreakingHttp(status, errorCode),
      sendBreakingRuntime: (errorCode) => this.sendBreakingRuntime(errorCode),
      trace: () => this.sendAppInsightsTrace(),
    };
  }

  dispose(): void {
    if (!this.isEnabled()) {
      return;
    }

    const globalWindow = window as TelemetryWindow;
    delete globalWindow.telemetryTest;
  }

  private isEnabled(): boolean {
    return (
      environment.environmentName === 'development' ||
      window.location.hostname === 'localhost' ||
      window.location.hostname === '127.0.0.1'
    );
  }

  private helpText(): string {
    return [
      'telemetryTest.http500()',
      'telemetryTest.http413()',
      'telemetryTest.runtime()',
      'telemetryTest.chunk()',
      'telemetryTest.sendBreakingHttp()',
      'telemetryTest.sendBreakingRuntime()',
      'telemetryTest.sendBreakingChunkLoad()',
      'await telemetryTest.postBreakingLog({ status: 503, errorCode: "Manual.Direct.503" })',
      'telemetryTest.trace()',
      'telemetryTest.event()',
      'telemetryTest.sendAppInsightsTrace("Manual trace test") // preview only',
      'telemetryTest.sendAppInsightsEvent("manual-telemetry-event", { testId: "dev" }) // preview only',
      'telemetryTest.sendAppInsightsTrace("Manual trace test", { testId: "dev" }, true) // sends',
      'telemetryTest.sendAppInsightsEvent("manual-telemetry-event", { testId: "dev" }, true) // sends',
    ].join('\n');
  }

  private sendBreakingHttp(status = 500, errorCode?: string): BreakingTestResult {
    const timestampUtc = Date.now();
    const resolvedStatus = Number.isFinite(status) ? Math.trunc(status) : 500;
    const resolvedErrorCode = errorCode ?? `Manual.Http.${resolvedStatus}`;
    const message = `Manual telemetry harness HTTP ${resolvedStatus} [${timestampUtc}]`;
    this.loggingService
      .logBreakingError({
        category: 'http',
        data: {
          errorCode: resolvedErrorCode,
          method: 'GET',
          requestId: `manual-http-${timestampUtc}`,
          requestIdSource: 'telemetry-dev-harness',
          status: resolvedStatus,
          url: '/manual/telemetry-test',
        },
        message,
        source: 'telemetry-dev-harness',
      })
      .subscribe();
    return {
      category: 'http',
      errorCode: resolvedErrorCode,
      message,
      queued: true,
      status: resolvedStatus,
      timestampUtc,
    };
  }

  private sendBreakingRuntime(errorCode = 'Manual.Runtime'): BreakingTestResult {
    const timestampUtc = Date.now();
    const message = `Manual telemetry harness runtime error [${timestampUtc}]`;
    this.loggingService
      .logBreakingError({
        category: 'runtime',
        data: {
          errorCode,
        },
        error: new Error(`Manual runtime error ${timestampUtc}`),
        message,
        source: 'telemetry-dev-harness',
      })
      .subscribe();
    return {
      category: 'runtime',
      errorCode,
      message,
      queued: true,
      timestampUtc,
    };
  }

  private sendBreakingChunkLoad(errorCode = 'Manual.ChunkLoad'): BreakingTestResult {
    const timestampUtc = Date.now();
    const message = `Manual telemetry harness chunk-load error [${timestampUtc}]`;
    this.loggingService
      .logBreakingError({
        category: 'chunk-load',
        data: {
          chunkOrModuleName: 'manual-chunk.js',
          errorCode,
          reloadTriggered: false,
        },
        error: new Error(`Manual chunk load error ${timestampUtc}`),
        message,
        source: 'telemetry-dev-harness',
      })
      .subscribe();
    return {
      category: 'chunk-load',
      errorCode,
      message,
      queued: true,
      timestampUtc,
    };
  }

  private sendAppInsightsTrace(
    message?: string,
    data?: Record<string, unknown>,
    send = false,
  ): AppInsightsTestResult {
    const timestampUtc = Date.now();
    const payload = {
      ...(data ?? {}),
      source: 'telemetry-dev-harness',
      testTimestampUtc: timestampUtc,
    };
    const resolvedMessage = message ?? `Manual App Insights trace [${timestampUtc}]`;
    if (send) {
      this.loggingService.log({
        data: payload,
        level: 'info',
        message: resolvedMessage,
      });
    }

    return {
      mode: send ? 'sent' : 'preview',
      name: resolvedMessage,
      properties: payload,
      queued: true,
      timestampUtc,
      type: 'trace',
    };
  }

  private sendAppInsightsEvent(
    name?: string,
    properties?: Record<string, unknown>,
    send = false,
  ): AppInsightsTestResult {
    const timestampUtc = Date.now();
    const payload = {
      ...(properties ?? {}),
      source: 'telemetry-dev-harness',
      testTimestampUtc: timestampUtc,
    };
    const resolvedName = name ?? 'manual-telemetry-event';
    if (send) {
      this.applicationInsightsService.trackEvent(resolvedName, payload);
    }

    return {
      mode: send ? 'sent' : 'preview',
      name: resolvedName,
      properties: payload,
      queued: true,
      timestampUtc,
      type: 'event',
    };
  }

  private async postBreakingLog(
    input?: BreakingLogInput,
  ): Promise<{ ok: boolean; status: number }> {
    const timestampUtc = Date.now();
    const snapshot = this.telemetryContextService.getSnapshot();
    const category = input?.category ?? 'runtime';
    const payload = {
      data: {
        breadcrumbs: this.telemetryContextService.getBreadcrumbs(),
        category,
        displayName: snapshot.displayName,
        environmentName: environment.environmentName ?? 'production',
        feature: snapshot.feature,
        isBreaking: true,
        normalizedRoute: snapshot.normalizedRoute,
        operationName: snapshot.operationName,
        sessionId: snapshot.sessionId,
        source: input?.source ?? 'telemetry-dev-harness',
        timestampUtc,
        traceId: snapshot.traceId,
        userId: snapshot.userId,
        ...(typeof input?.status === 'number' ? { status: Math.trunc(input.status) } : {}),
        ...(input?.errorCode ? { errorCode: input.errorCode } : {}),
        ...(input?.data ?? {}),
      },
      level: 'error',
      message: input?.message ?? `Manual direct /logs test [${timestampUtc}]`,
    };

    const response = await fetch(`${environment.apiUrl}/logs`, {
      body: JSON.stringify(payload),
      credentials: 'include',
      headers: {
        'Content-Type': 'application/json',
      },
      method: 'POST',
    });

    return {
      ok: response.ok,
      status: response.status,
    };
  }
}
