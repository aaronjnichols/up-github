import { TestBed } from '@angular/core/testing';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { LoggingService } from 'app/services/logging/logging-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TelemetryDevHarnessService } from './telemetry-dev-harness-service';

describe('TelemetryDevHarnessService', () => {
  let service: TelemetryDevHarnessService;
  let applicationInsightsServiceSpy: {
    trackEvent: ReturnType<typeof vi.fn>;
  };
  let loggingServiceSpy: {
    log: ReturnType<typeof vi.fn>;
    logBreakingError: ReturnType<typeof vi.fn>;
  };
  let telemetryContextServiceSpy: {
    getBreadcrumbs: ReturnType<typeof vi.fn>;
    getSnapshot: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    applicationInsightsServiceSpy = {
      trackEvent: vi.fn(),
    };
    loggingServiceSpy = {
      log: vi.fn().mockReturnValue(of(null)),
      logBreakingError: vi.fn().mockReturnValue(of(null)),
    };
    telemetryContextServiceSpy = {
      getBreadcrumbs: vi.fn().mockReturnValue([]),
      getSnapshot: vi.fn().mockReturnValue({
        displayName: 'Test User',
        feature: 'telemetry',
        normalizedRoute: '/support',
        operationName: 'Support.Test',
        sessionId: 'session-1',
        traceId: 'trace-1',
        userId: 'user-1',
      }),
    };

    TestBed.configureTestingModule({
      providers: [
        TelemetryDevHarnessService,
        {
          provide: ApplicationInsightsService,
          useValue: applicationInsightsServiceSpy as unknown as ApplicationInsightsService,
        },
        {
          provide: LoggingService,
          useValue: loggingServiceSpy as unknown as LoggingService,
        },
        {
          provide: TelemetryContextService,
          useValue: telemetryContextServiceSpy as unknown as TelemetryContextService,
        },
      ],
    });

    service = TestBed.inject(TelemetryDevHarnessService);
  });

  afterEach(() => {
    delete (window as Window & { telemetryTest?: unknown }).telemetryTest;
    vi.restoreAllMocks();
  });

  it('should register telemetryTest helper on initialize', () => {
    service.initialize();

    const harness = (window as Window & { telemetryTest?: Record<string, unknown> }).telemetryTest;

    expect(harness).toBeDefined();
    expect(typeof harness?.['event']).toBe('function');
    expect(typeof harness?.['help']).toBe('function');
    expect(typeof harness?.['http500']).toBe('function');
    expect(typeof harness?.['runtime']).toBe('function');
    expect(typeof harness?.['trace']).toBe('function');
    expect(typeof harness?.['sendBreakingHttp']).toBe('function');
  });

  it('should send breaking http logs from harness and return a queued result', () => {
    service.initialize();
    const harness = (
      window as Window & {
        telemetryTest?: {
          sendBreakingHttp: (
            status?: number,
            errorCode?: string,
          ) => { errorCode: string; queued: true; status?: number };
        };
      }
    ).telemetryTest;

    const result = harness?.sendBreakingHttp(503, 'Manual.Http.503');

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        category: 'http',
        data: expect.objectContaining({
          errorCode: 'Manual.Http.503',
          status: 503,
        }),
      }),
    );
    expect(result).toEqual(
      expect.objectContaining({
        errorCode: 'Manual.Http.503',
        queued: true,
        status: 503,
      }),
    );
  });

  it('should post direct breaking log payload to logs endpoint', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockResolvedValue({
      ok: true,
      status: 200,
    } as Response);

    service.initialize();
    const harness = (
      window as Window & {
        telemetryTest?: {
          postBreakingLog: (input?: { errorCode?: string; status?: number }) => Promise<{
            ok: boolean;
            status: number;
          }>;
        };
      }
    ).telemetryTest;

    const result = await harness!.postBreakingLog({
      errorCode: 'Manual.Direct.500',
      status: 500,
    });

    expect(fetchSpy).toHaveBeenCalledWith(
      expect.stringContaining('/logs'),
      expect.objectContaining({
        credentials: 'include',
        method: 'POST',
      }),
    );
    expect(result).toEqual({
      ok: true,
      status: 200,
    });
  });

  it('should preview app insights trace and event by default without sending', () => {
    service.initialize();
    const harness = (
      window as Window & {
        telemetryTest?: {
          sendAppInsightsEvent: (
            name?: string,
            properties?: Record<string, unknown>,
            send?: boolean,
          ) => { mode: 'preview' | 'sent'; queued: true; type: 'event' | 'trace' };
          sendAppInsightsTrace: (
            message?: string,
            data?: Record<string, unknown>,
            send?: boolean,
          ) => { mode: 'preview' | 'sent'; queued: true; type: 'event' | 'trace' };
        };
      }
    ).telemetryTest;

    const traceResult = harness!.sendAppInsightsTrace('Manual trace test');
    const eventResult = harness!.sendAppInsightsEvent('manual-event', { testId: 'dev' });

    expect(traceResult).toEqual(
      expect.objectContaining({ mode: 'preview', queued: true, type: 'trace' }),
    );
    expect(eventResult).toEqual(
      expect.objectContaining({ mode: 'preview', queued: true, type: 'event' }),
    );
    expect(loggingServiceSpy.log).not.toHaveBeenCalled();
    expect(applicationInsightsServiceSpy.trackEvent).not.toHaveBeenCalled();
  });

  it('should send app insights trace and event when explicitly requested', () => {
    service.initialize();
    const harness = (
      window as Window & {
        telemetryTest?: {
          sendAppInsightsEvent: (
            name?: string,
            properties?: Record<string, unknown>,
            send?: boolean,
          ) => { mode: 'preview' | 'sent'; queued: true; type: 'event' | 'trace' };
          sendAppInsightsTrace: (
            message?: string,
            data?: Record<string, unknown>,
            send?: boolean,
          ) => { mode: 'preview' | 'sent'; queued: true; type: 'event' | 'trace' };
        };
      }
    ).telemetryTest;

    const traceResult = harness!.sendAppInsightsTrace('Manual trace test', { testId: 'dev' }, true);
    const eventResult = harness!.sendAppInsightsEvent('manual-event', { testId: 'dev' }, true);

    expect(traceResult).toEqual(
      expect.objectContaining({ mode: 'sent', queued: true, type: 'trace' }),
    );
    expect(eventResult).toEqual(
      expect.objectContaining({ mode: 'sent', queued: true, type: 'event' }),
    );
    expect(loggingServiceSpy.log).toHaveBeenCalledTimes(1);
    expect(applicationInsightsServiceSpy.trackEvent).toHaveBeenCalledTimes(1);
  });
});
