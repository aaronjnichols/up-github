import { Injectable } from '@angular/core';

export type BreadcrumbActionType =
  | 'apply-filter'
  | 'click'
  | 'navigate'
  | 'save'
  | 'select-tab'
  | 'start-upload'
  | 'submit'
  | 'system';

export type TelemetryBreadcrumb = {
  actionName: string;
  actionType: BreadcrumbActionType;
  feature: string;
  operationName: string;
  route: string;
  timestampUtc: number;
  traceId: string;
};

export type TelemetrySnapshot = {
  displayName?: string;
  feature: string;
  normalizedRoute: string;
  operationName: string;
  sessionId: string;
  traceId: string;
  userId?: string;
};

export type TelemetryHealthEvent = {
  eventName: string;
  properties: Record<string, unknown>;
  timestampUtc: number;
};

type PendingOperationContext = {
  createdAtUtc: number;
  snapshot: TelemetrySnapshot;
};

@Injectable({
  providedIn: 'root',
})
export class TelemetryContextService {
  private readonly breadcrumbLimit = 20;
  private readonly healthEventLimit = 20;
  private readonly operationContextRetentionMs = 10_000;
  private readonly reportedHealthIssueKeys = new Set<string>();
  private readonly sessionStorageKey = 'unified-platform.telemetry.session-id';

  private readonly breadcrumbs: TelemetryBreadcrumb[] = [];
  private readonly pendingOperationContexts: PendingOperationContext[] = [];
  private readonly telemetryHealthEvents: TelemetryHealthEvent[] = [];
  private currentFeature = this.getFeature('/');
  private currentNormalizedRoute = this.normalizePath('/');
  private currentOperationName = this.currentNormalizedRoute;
  private currentTraceId = this.createTraceId();
  private displayName?: string;
  private fallbackSessionId?: string;
  private userId?: string;

  createSpanId(): string {
    return this.randomHex(16);
  }

  createTraceId(): string {
    return this.randomHex(32);
  }

  createTraceparent(traceId: string, spanId: string): string {
    return `00-${traceId}-${spanId}-01`;
  }

  getBreadcrumbs(): TelemetryBreadcrumb[] {
    return [...this.breadcrumbs];
  }

  getSnapshot(): TelemetrySnapshot {
    return {
      displayName: this.displayName,
      feature: this.currentFeature,
      normalizedRoute: this.currentNormalizedRoute,
      operationName: this.currentOperationName,
      sessionId: this.getSessionId(),
      traceId: this.currentTraceId,
      userId: this.userId,
    };
  }

  getTelemetryHealthEvents(): TelemetryHealthEvent[] {
    return [...this.telemetryHealthEvents];
  }

  consumePendingOperationContext(): TelemetrySnapshot | undefined {
    this.trimExpiredOperationContexts();
    const nextContext = this.pendingOperationContexts.shift();
    return nextContext?.snapshot;
  }

  recordAction(
    actionType: BreadcrumbActionType,
    actionName: string,
    overrides?: Partial<
      Pick<TelemetryBreadcrumb, 'feature' | 'operationName' | 'route' | 'traceId'>
    >,
  ): void {
    const snapshot = this.getSnapshot();

    this.pushBreadcrumb({
      actionName,
      actionType,
      feature: overrides?.feature ?? snapshot.feature,
      operationName: overrides?.operationName ?? snapshot.operationName,
      route: overrides?.route ?? snapshot.normalizedRoute,
      timestampUtc: Date.now(),
      traceId: overrides?.traceId ?? snapshot.traceId,
    });
  }

  setOperationContext(operationName: string, feature?: string): string {
    this.currentOperationName = operationName || this.currentNormalizedRoute;
    this.currentFeature =
      feature || this.currentFeature || this.getFeature(this.currentNormalizedRoute);
    this.currentTraceId = this.createTraceId();
    this.pendingOperationContexts.push({
      createdAtUtc: Date.now(),
      snapshot: this.getSnapshot(),
    });
    this.trimExpiredOperationContexts();
    return this.currentTraceId;
  }

  setRouteContext(normalizedRoute: string): void {
    this.currentNormalizedRoute = this.normalizePath(normalizedRoute);
    this.currentFeature = this.getFeature(this.currentNormalizedRoute);
    this.currentOperationName = this.currentNormalizedRoute;
    this.currentTraceId = this.createTraceId();
    this.recordAction('navigate', `Navigated to ${this.currentNormalizedRoute}`);
  }

  setUserContext(userId?: string, displayName?: string): void {
    this.userId = userId;
    this.displayName = displayName;
  }

  private getFeature(route: string): string {
    const [firstSegment] = route.replace(/^\//, '').split('/');
    return firstSegment || 'root';
  }

  private getSessionId(): string {
    try {
      const existingSessionId = window.sessionStorage.getItem(this.sessionStorageKey);
      if (existingSessionId) {
        this.fallbackSessionId = existingSessionId;
        return existingSessionId;
      }

      const nextSessionId = this.createTraceId();
      window.sessionStorage.setItem(this.sessionStorageKey, nextSessionId);
      this.fallbackSessionId = nextSessionId;
      return nextSessionId;
    } catch (error) {
      this.reportTelemetryHealthIssue(
        'ClientTelemetry.SessionStorageUnavailable',
        {
          reason: this.getErrorMessage(error),
        },
        'session-storage-unavailable',
      );
      if (!this.fallbackSessionId) {
        this.fallbackSessionId = this.createTraceId();
      }

      return this.fallbackSessionId;
    }
  }

  private normalizePath(path: string): string {
    return path ? (path.startsWith('/') ? path : `/${path}`) : '/';
  }

  private randomHex(length: number): string {
    const byteLength = Math.ceil(length / 2);
    const bytes = new Uint8Array(byteLength);

    try {
      if (typeof crypto === 'undefined' || typeof crypto.getRandomValues !== 'function') {
        throw new Error('crypto.getRandomValues is unavailable');
      }
      crypto.getRandomValues(bytes);
    } catch (error) {
      this.reportTelemetryHealthIssue(
        'ClientTelemetry.CryptoFallbackUsed',
        {
          reason: this.getErrorMessage(error),
        },
        'crypto-fallback-used',
      );
      for (let index = 0; index < byteLength; index += 1) {
        bytes[index] = Math.floor(Math.random() * 256);
      }
    }

    return Array.from(bytes, (value) => value.toString(16).padStart(2, '0'))
      .join('')
      .slice(0, length);
  }

  private getErrorMessage(error: unknown): string {
    if (error instanceof Error && error.message) {
      return error.message;
    }
    return String(error ?? 'unknown');
  }

  private pushBreadcrumb(breadcrumb: TelemetryBreadcrumb): void {
    this.breadcrumbs.push(breadcrumb);
    if (this.breadcrumbs.length > this.breadcrumbLimit) {
      this.breadcrumbs.splice(0, this.breadcrumbs.length - this.breadcrumbLimit);
    }
  }

  private reportTelemetryHealthIssue(
    eventName: string,
    properties: Record<string, unknown>,
    dedupeKey: string,
  ): void {
    if (this.reportedHealthIssueKeys.has(dedupeKey)) {
      return;
    }

    this.reportedHealthIssueKeys.add(dedupeKey);
    const event = {
      eventName,
      properties,
      timestampUtc: Date.now(),
    };

    this.telemetryHealthEvents.push(event);
    if (this.telemetryHealthEvents.length > this.healthEventLimit) {
      this.telemetryHealthEvents.splice(
        0,
        this.telemetryHealthEvents.length - this.healthEventLimit,
      );
    }

    this.pushBreadcrumb({
      actionName: `Telemetry health: ${eventName}`,
      actionType: 'system',
      feature: this.currentFeature,
      operationName: this.currentOperationName,
      route: this.currentNormalizedRoute,
      timestampUtc: event.timestampUtc,
      traceId: this.currentTraceId,
    });
  }

  private trimExpiredOperationContexts(): void {
    const now = Date.now();
    while (this.pendingOperationContexts.length > 0) {
      const oldest = this.pendingOperationContexts[0];
      if (!oldest || now - oldest.createdAtUtc <= this.operationContextRetentionMs) {
        break;
      }
      this.pendingOperationContexts.shift();
    }
  }
}
