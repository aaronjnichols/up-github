import { inject, Injectable, OnDestroy } from '@angular/core';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';

type LongTaskAggregate = {
  count: number;
  feature: string;
  maxDurationMs: number;
  operationName: string;
  route: string;
  totalDurationMs: number;
  traceId: string;
};

@Injectable({
  providedIn: 'root',
})
export class LongTaskMonitorService implements OnDestroy {
  private readonly aggregateThresholdMs = 5_000;
  private readonly aggregates = new Map<string, LongTaskAggregate>();
  private readonly applicationInsightsService = inject(ApplicationInsightsService);
  private readonly flushIntervalMs = 60_000;
  private readonly rawThresholdMs = 10_000;
  private readonly telemetryContextService = inject(TelemetryContextService);

  private flushTimerId?: number;
  private initialized = false;
  private observer?: PerformanceObserver;

  initialize(): void {
    if (this.initialized) {
      return;
    }

    this.initialized = true;

    if (
      typeof PerformanceObserver === 'undefined' ||
      !Array.isArray(PerformanceObserver.supportedEntryTypes) ||
      !PerformanceObserver.supportedEntryTypes.includes('longtask')
    ) {
      return;
    }

    this.observer = new PerformanceObserver((list) => {
      for (const entry of list.getEntries()) {
        this.handleLongTask(entry.duration);
      }
    });

    this.observer.observe({
      buffered: true,
      type: 'longtask',
    });

    this.flushTimerId = window.setInterval(() => this.flushAggregates(), this.flushIntervalMs);
    window.addEventListener('pagehide', this.handlePageHide);
  }

  ngOnDestroy(): void {
    if (this.flushTimerId) {
      window.clearInterval(this.flushTimerId);
    }

    this.observer?.disconnect();
    window.removeEventListener('pagehide', this.handlePageHide);
  }

  private flushAggregates(): void {
    for (const aggregate of this.aggregates.values()) {
      this.applicationInsightsService.trackLongTaskAggregate({
        count: aggregate.count,
        durationThresholdMs: this.aggregateThresholdMs,
        feature: aggregate.feature,
        maxDurationMs: Math.round(aggregate.maxDurationMs),
        operationName: aggregate.operationName,
        route: aggregate.route,
        totalDurationMs: Math.round(aggregate.totalDurationMs),
        traceId: aggregate.traceId,
      });
    }

    this.aggregates.clear();
  }

  private handleLongTask(durationMs: number): void {
    if (durationMs < this.aggregateThresholdMs) {
      return;
    }

    const snapshot = this.telemetryContextService.getSnapshot();
    const aggregateKey = `${snapshot.normalizedRoute}|${snapshot.feature}|${snapshot.operationName}`;
    const existingAggregate = this.aggregates.get(aggregateKey);

    if (existingAggregate) {
      existingAggregate.count += 1;
      existingAggregate.maxDurationMs = Math.max(existingAggregate.maxDurationMs, durationMs);
      existingAggregate.totalDurationMs += durationMs;
      existingAggregate.traceId = snapshot.traceId;
    } else {
      this.aggregates.set(aggregateKey, {
        count: 1,
        feature: snapshot.feature,
        maxDurationMs: durationMs,
        operationName: snapshot.operationName,
        route: snapshot.normalizedRoute,
        totalDurationMs: durationMs,
        traceId: snapshot.traceId,
      });
    }

    if (durationMs >= this.rawThresholdMs) {
      this.applicationInsightsService.trackLongTaskRaw({
        durationMs: Math.round(durationMs),
        feature: snapshot.feature,
        operationName: snapshot.operationName,
        route: snapshot.normalizedRoute,
        traceId: snapshot.traceId,
      });
    }
  }

  private readonly handlePageHide = (): void => {
    this.flushAggregates();
  };
}
