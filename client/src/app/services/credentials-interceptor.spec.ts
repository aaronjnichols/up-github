import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { credentialsInterceptor } from 'app/services/credentials-interceptor';
import { LoggingService } from 'app/services/logging/logging-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { of } from 'rxjs';
import { vi } from 'vitest';

describe('credentialsInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let telemetryContextService: TelemetryContextService;
  let loggingServiceSpy: {
    logBreakingError: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    loggingServiceSpy = {
      logBreakingError: vi.fn().mockReturnValue(of(null)),
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([credentialsInterceptor])),
        provideHttpClientTesting(),
        TelemetryContextService,
        { provide: LoggingService, useValue: loggingServiceSpy as unknown as LoggingService },
        provideZonelessChangeDetection(),
      ],
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    telemetryContextService = TestBed.inject(TelemetryContextService);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should add credentials and traceparent to outgoing requests', () => {
    http.get('/api/test').subscribe();

    const req = httpMock.expectOne('/api/test');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.headers.get('traceparent')).toMatch(/^00-[0-9a-f]{32}-[0-9a-f]{16}-01$/);
    req.flush({});
  });

  it('should apply queued operation contexts in request order', () => {
    const firstTraceId = telemetryContextService.setOperationContext(
      'Support.Trending.Load',
      'support',
    );
    const secondTraceId = telemetryContextService.setOperationContext(
      'Support.Article.LoadPublished',
      'support',
    );

    http.get('/api/first').subscribe();
    http.get('/api/second').subscribe();

    const firstRequest = httpMock.expectOne('/api/first');
    const secondRequest = httpMock.expectOne('/api/second');

    expect(firstRequest.request.headers.get('traceparent')).toContain(firstTraceId);
    expect(secondRequest.request.headers.get('traceparent')).toContain(secondTraceId);

    firstRequest.flush({});
    secondRequest.flush({});
  });

  it('should not log expected auth failures', () => {
    http.get('/api/test').subscribe({
      error: () => undefined,
    });

    const req = httpMock.expectOne('/api/test');
    req.flush('Unauthorized', { status: 401, statusText: 'Unauthorized' });

    expect(loggingServiceSpy.logBreakingError).not.toHaveBeenCalled();
  });

  it('should log breaking http failures with normalized response header ids', () => {
    const expectedTraceId = telemetryContextService.setOperationContext(
      'Support.Trending.Load',
      'support',
    );
    http.get('/api/test').subscribe({
      error: () => undefined,
    });

    const req = httpMock.expectOne('/api/test');
    telemetryContextService.setOperationContext('Support.Article.LoadPublished', 'support');
    req.flush(
      { errorCode: 'SERVER_FAILURE' },
      {
        headers: {
          'request-id': 'server-request-id',
          'retry-after': '120',
          'server-timing': 'app;dur=12.5',
          traceparent: '00-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-bbbbbbbbbbbbbbbb-01',
        },
        status: 500,
        statusText: 'Server Error',
      },
    );

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        category: 'http',
        data: expect.objectContaining({
          errorCode: 'SERVER_FAILURE',
          requestId: 'server-request-id',
          requestIdSource: 'request-id',
          responseServerTiming: 'app;dur=12.5',
          responseTraceparent: '00-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-bbbbbbbbbbbbbbbb-01',
          retryAfter: '120',
          operationName: 'Support.Trending.Load',
          traceId: expectedTraceId,
          status: 500,
        }),
      }),
    );
  });

  it('should prefer request-id when multiple request id headers are present', () => {
    http.get('/api/test').subscribe({
      error: () => undefined,
    });

    const req = httpMock.expectOne('/api/test');
    req.flush(
      { errorCode: 'SERVER_FAILURE' },
      {
        headers: {
          'request-id': 'request-id-header',
          'x-correlation-id': 'x-correlation-id-header',
          'x-request-id': 'x-request-id-header',
        },
        status: 500,
        statusText: 'Server Error',
      },
    );

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        data: expect.objectContaining({
          requestId: 'request-id-header',
          requestIdSource: 'request-id',
        }),
      }),
    );
  });

  it('should fall back to x-correlation-id when request-id is not present', () => {
    http.get('/api/test').subscribe({
      error: () => undefined,
    });

    const req = httpMock.expectOne('/api/test');
    req.flush(
      { errorCode: 'SERVER_FAILURE' },
      {
        headers: {
          'x-correlation-id': 'x-correlation-id-header',
          'x-request-id': 'x-request-id-header',
        },
        status: 500,
        statusText: 'Server Error',
      },
    );

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        data: expect.objectContaining({
          requestId: 'x-correlation-id-header',
          requestIdSource: 'x-correlation-id',
        }),
      }),
    );
  });

  it('should log 413 and 414 responses as breaking http failures', () => {
    http.get('/api/test').subscribe({
      error: () => undefined,
    });

    const firstRequest = httpMock.expectOne('/api/test');
    firstRequest.flush('Payload Too Large', { status: 413, statusText: 'Payload Too Large' });

    http.get('/api/test').subscribe({
      error: () => undefined,
    });

    const secondRequest = httpMock.expectOne('/api/test');
    secondRequest.flush('URI Too Long', { status: 414, statusText: 'URI Too Long' });

    expect(loggingServiceSpy.logBreakingError).toHaveBeenNthCalledWith(
      1,
      expect.objectContaining({
        category: 'http',
        data: expect.objectContaining({
          status: 413,
        }),
      }),
    );
    expect(loggingServiceSpy.logBreakingError).toHaveBeenNthCalledWith(
      2,
      expect.objectContaining({
        category: 'http',
        data: expect.objectContaining({
          status: 414,
        }),
      }),
    );
  });

  it('should capture server error details and stack trace from backend payload', () => {
    http.get('/api/test').subscribe({
      error: () => undefined,
    });

    const req = httpMock.expectOne('/api/test');
    req.flush(
      {
        detail: 'The server failed while loading records.',
        exceptionType: 'System.InvalidOperationException',
        message: 'Unhandled server exception',
        stackTrace: 'at Api.Controllers.DemoController.Get() in DemoController.cs:line 42',
        title: 'Server failure',
        traceId: '00-cccccccccccccccccccccccccccccccc-dddddddddddddddd-01',
      },
      {
        status: 500,
        statusText: 'Server Error',
      },
    );

    expect(loggingServiceSpy.logBreakingError).toHaveBeenCalledWith(
      expect.objectContaining({
        data: expect.objectContaining({
          serverErrorDetail: 'The server failed while loading records.',
          serverErrorMessage: 'Unhandled server exception',
          serverErrorStackTrace:
            'at Api.Controllers.DemoController.Get() in DemoController.cs:line 42',
          serverErrorTitle: 'Server failure',
          serverErrorTraceId: '00-cccccccccccccccccccccccccccccccc-dddddddddddddddd-01',
          serverErrorType: 'System.InvalidOperationException',
          status: 500,
        }),
      }),
    );
  });
});
