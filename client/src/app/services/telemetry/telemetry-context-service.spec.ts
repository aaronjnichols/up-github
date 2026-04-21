import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TelemetryContextService } from './telemetry-context-service';

describe('TelemetryContextService', () => {
  let service: TelemetryContextService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [TelemetryContextService],
    });
    service = TestBed.inject(TelemetryContextService);
  });

  it('should keep only the last 20 breadcrumbs', () => {
    for (let index = 1; index <= 25; index += 1) {
      service.recordAction('click', `Clicked Action ${index}`);
    }

    const breadcrumbs = service.getBreadcrumbs();

    expect(breadcrumbs).toHaveLength(20);
    expect(breadcrumbs[0]?.actionName).toBe('Clicked Action 6');
    expect(breadcrumbs[19]?.actionName).toBe('Clicked Action 25');
  });

  it('should set operation context and create a new trace id', () => {
    const originalTraceId = service.getSnapshot().traceId;

    const nextTraceId = service.setOperationContext('TaskTracker.Project.Save', 'task-tracker');
    const snapshot = service.getSnapshot();

    expect(nextTraceId).toHaveLength(32);
    expect(snapshot.operationName).toBe('TaskTracker.Project.Save');
    expect(snapshot.feature).toBe('task-tracker');
    expect(snapshot.traceId).toBe(nextTraceId);
    expect(snapshot.traceId).not.toBe(originalTraceId);
  });

  it('should queue operation contexts for request correlation', () => {
    const firstTraceId = service.setOperationContext('Support.Trending.Load', 'support');
    const secondTraceId = service.setOperationContext('Support.Article.LoadPublished', 'support');

    const firstContext = service.consumePendingOperationContext();
    const secondContext = service.consumePendingOperationContext();
    const thirdContext = service.consumePendingOperationContext();

    expect(firstContext).toEqual(
      expect.objectContaining({
        operationName: 'Support.Trending.Load',
        traceId: firstTraceId,
      }),
    );
    expect(secondContext).toEqual(
      expect.objectContaining({
        operationName: 'Support.Article.LoadPublished',
        traceId: secondTraceId,
      }),
    );
    expect(thirdContext).toBeUndefined();
  });

  it('should set route context and record navigate breadcrumb', () => {
    service.setRouteContext('/whiteboard/123');
    const snapshot = service.getSnapshot();
    const breadcrumbs = service.getBreadcrumbs();

    expect(snapshot.normalizedRoute).toBe('/whiteboard/123');
    expect(snapshot.operationName).toBe('/whiteboard/123');
    expect(snapshot.feature).toBe('whiteboard');
    expect(breadcrumbs[breadcrumbs.length - 1]).toEqual(
      expect.objectContaining({
        actionName: 'Navigated to /whiteboard/123',
        actionType: 'navigate',
        route: '/whiteboard/123',
      }),
    );
  });

  it('should build a valid traceparent format', () => {
    const traceId = service.createTraceId();
    const spanId = service.createSpanId();
    const traceparent = service.createTraceparent(traceId, spanId);

    expect(traceparent).toMatch(/^00-[0-9a-f]{32}-[0-9a-f]{16}-01$/);
  });

  it('should record telemetry health when session storage is unavailable', () => {
    window.sessionStorage.removeItem('unified-platform.telemetry.session-id');
    const setItemSpy = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('session storage blocked');
    });

    const snapshot = service.getSnapshot();
    const secondSnapshot = service.getSnapshot();
    const healthEvents = service.getTelemetryHealthEvents();
    const breadcrumbs = service.getBreadcrumbs();

    expect(snapshot.sessionId).toHaveLength(32);
    expect(secondSnapshot.sessionId).toBe(snapshot.sessionId);
    expect(
      healthEvents.some((event) => event.eventName === 'ClientTelemetry.SessionStorageUnavailable'),
    ).toBe(true);
    expect(
      breadcrumbs.some(
        (breadcrumb) =>
          breadcrumb.actionType === 'system' &&
          breadcrumb.actionName.includes('ClientTelemetry.SessionStorageUnavailable'),
      ),
    ).toBe(true);

    setItemSpy.mockRestore();
  });

  it('should record telemetry health when crypto fallback is used', () => {
    const cryptoSpy = vi.spyOn(window.crypto, 'getRandomValues').mockImplementation((() => {
      throw new Error('crypto failure');
    }) as typeof window.crypto.getRandomValues);

    const traceId = service.createTraceId();
    const healthEvents = service.getTelemetryHealthEvents();

    expect(traceId).toHaveLength(32);
    expect(
      healthEvents.some((event) => event.eventName === 'ClientTelemetry.CryptoFallbackUsed'),
    ).toBe(true);

    cryptoSpy.mockRestore();
  });
});
