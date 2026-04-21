import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { LoggingService } from 'app/services/logging/logging-service';
import { ClientLog } from 'app/services/logging/viewmodels';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { vi } from 'vitest';

describe('LoggingService', () => {
  let applicationInsightsServiceSpy: {
    trackBreakingError: ReturnType<typeof vi.fn>;
    trackLog: ReturnType<typeof vi.fn>;
  };
  let fetchSpy: ReturnType<typeof vi.fn>;
  let service: LoggingService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    applicationInsightsServiceSpy = {
      trackBreakingError: vi.fn(),
      trackLog: vi.fn(),
    };
    fetchSpy = vi.fn().mockResolvedValue({ ok: true });
    vi.stubGlobal('fetch', fetchSpy);

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        LoggingService,
        TelemetryContextService,
        {
          provide: ApplicationInsightsService,
          useValue: applicationInsightsServiceSpy as unknown as ApplicationInsightsService,
        },
        provideZonelessChangeDetection(),
      ],
    });
    service = TestBed.inject(LoggingService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    vi.unstubAllGlobals();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should send a log message to the server', () => {
    const log: ClientLog = { level: 'info', message: 'test' };

    service.log(log).subscribe();

    httpMock.expectNone((request) => request.url.endsWith('/logs'));
    expect(applicationInsightsServiceSpy.trackLog).toHaveBeenCalledWith(log);
  });

  it('should send breaking errors to client logs and app insights', () => {
    service
      .logBreakingError({
        category: 'http',
        data: {
          errorCode: 'SERVER_FAILURE',
          status: 500,
          url: '/api/test',
        },
        error: new Error('request failed'),
        message: 'Client breaking HTTP failure',
        source: 'credentials-interceptor',
      })
      .subscribe();

    const req = httpMock.expectOne((request) => request.url.endsWith('/logs'));
    expect(req.request.body.data.category).toBe('http');
    expect(req.request.body.data.traceId).toEqual(expect.any(String));
    expect(req.request.body.data.breadcrumbs).toEqual(expect.any(Array));
    expect(applicationInsightsServiceSpy.trackBreakingError).toHaveBeenCalled();
    req.flush({});
  });

  it('should keep snapshot route when caller data includes normalizedRoute', () => {
    service
      .logBreakingError({
        category: 'runtime',
        data: {
          normalizedRoute: '',
        },
        message: 'Runtime failure',
        source: 'global-error-handler',
      })
      .subscribe();

    const req = httpMock.expectOne((request) => request.url.endsWith('/logs'));
    expect(req.request.body.data.normalizedRoute).toBe('/');
    req.flush({});
  });

  it('should preserve caller telemetry context fields when provided', () => {
    service
      .logBreakingError({
        category: 'http',
        data: {
          breadcrumbs: ['request-started'],
          normalizedRoute: '/taskTracker/board/42',
          operationName: 'GET /api/tasks',
          traceId: 'trace-from-request',
        },
        message: 'Client breaking HTTP failure',
        source: 'credentials-interceptor',
      })
      .subscribe();

    const req = httpMock.expectOne((request) => request.url.endsWith('/logs'));
    expect(req.request.body.data.breadcrumbs).toEqual(['request-started']);
    expect(req.request.body.data.normalizedRoute).toBe('/taskTracker/board/42');
    expect(req.request.body.data.operationName).toBe('GET /api/tasks');
    expect(req.request.body.data.traceId).toBe('trace-from-request');
    req.flush({});
  });

  it('should suppress duplicate breaking client logs within the dedupe window', () => {
    service
      .logBreakingError({
        category: 'runtime',
        message: 'Unhandled client runtime error',
        source: 'global-error-handler',
      })
      .subscribe();

    const req = httpMock.expectOne((request) => request.url.endsWith('/logs'));
    req.flush({});

    service
      .logBreakingError({
        category: 'runtime',
        message: 'Unhandled client runtime error',
        source: 'global-error-handler',
      })
      .subscribe();

    httpMock.expectNone((request) => request.url.endsWith('/logs'));
    expect(applicationInsightsServiceSpy.trackBreakingError).toHaveBeenCalledTimes(2);
  });

  it('should use keepalive transport for unload-safe breaking logs', async () => {
    await new Promise<void>((resolve) => {
      service
        .logBreakingError({
          category: 'chunk-load',
          message: 'Client chunk or module load failure',
          source: 'global-error-handler',
          transport: 'keepalive',
        })
        .subscribe({
          complete: () => resolve(),
        });
    });

    httpMock.expectNone((request) => request.url.endsWith('/logs'));
    expect(fetchSpy).toHaveBeenCalledWith(
      expect.stringContaining('/logs'),
      expect.objectContaining({
        credentials: 'include',
        keepalive: true,
        method: 'POST',
      }),
    );
  });
});
