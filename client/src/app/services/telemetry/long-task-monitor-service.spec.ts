import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { LongTaskMonitorService } from './long-task-monitor-service';

describe('LongTaskMonitorService', () => {
  let service: LongTaskMonitorService;
  let applicationInsightsServiceMock: {
    trackLongTaskAggregate: ReturnType<typeof vi.fn>;
    trackLongTaskRaw: ReturnType<typeof vi.fn>;
  };
  let telemetryContextServiceMock: {
    getSnapshot: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    applicationInsightsServiceMock = {
      trackLongTaskAggregate: vi.fn(),
      trackLongTaskRaw: vi.fn(),
    };
    telemetryContextServiceMock = {
      getSnapshot: vi.fn().mockReturnValue({
        feature: 'whiteboard',
        normalizedRoute: '/whiteboard/42',
        operationName: 'Whiteboard.Board.Load',
        sessionId: 'session-id',
        traceId: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
      }),
    };

    TestBed.configureTestingModule({
      providers: [
        LongTaskMonitorService,
        provideZonelessChangeDetection(),
        { provide: ApplicationInsightsService, useValue: applicationInsightsServiceMock },
        { provide: TelemetryContextService, useValue: telemetryContextServiceMock },
      ],
    });

    service = TestBed.inject(LongTaskMonitorService);
  });

  it('should ignore tasks below the aggregate threshold', () => {
    (service as unknown as { handleLongTask: (durationMs: number) => void }).handleLongTask(4999);
    (service as unknown as { flushAggregates: () => void }).flushAggregates();

    expect(applicationInsightsServiceMock.trackLongTaskAggregate).not.toHaveBeenCalled();
    expect(applicationInsightsServiceMock.trackLongTaskRaw).not.toHaveBeenCalled();
  });

  it('should aggregate long tasks and emit raw events for tasks over 10 seconds', () => {
    (service as unknown as { handleLongTask: (durationMs: number) => void }).handleLongTask(6000);
    (service as unknown as { handleLongTask: (durationMs: number) => void }).handleLongTask(12000);
    (service as unknown as { flushAggregates: () => void }).flushAggregates();

    expect(applicationInsightsServiceMock.trackLongTaskRaw).toHaveBeenCalledWith(
      expect.objectContaining({
        durationMs: 12000,
        feature: 'whiteboard',
        operationName: 'Whiteboard.Board.Load',
        route: '/whiteboard/42',
      }),
    );

    expect(applicationInsightsServiceMock.trackLongTaskAggregate).toHaveBeenCalledWith(
      expect.objectContaining({
        count: 2,
        durationThresholdMs: 5000,
        maxDurationMs: 12000,
        totalDurationMs: 18000,
        feature: 'whiteboard',
        operationName: 'Whiteboard.Board.Load',
        route: '/whiteboard/42',
      }),
    );
  });
});
