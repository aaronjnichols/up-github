import { HttpErrorResponse, HttpEvent, HttpHandlerFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { LoggingService } from 'app/services/logging/logging-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { Observable, tap } from 'rxjs';

export function credentialsInterceptor(
  req: HttpRequest<unknown>,
  next: HttpHandlerFn,
): Observable<HttpEvent<unknown>> {
  const loggingService = inject(LoggingService);
  const telemetryContextService = inject(TelemetryContextService);
  const snapshot =
    telemetryContextService.consumePendingOperationContext() ??
    telemetryContextService.getSnapshot();
  const requestBreadcrumbs = telemetryContextService.getBreadcrumbs();
  const spanId = telemetryContextService.createSpanId();
  const requestTraceparent = telemetryContextService.createTraceparent(snapshot.traceId, spanId);

  const newRequest = req.clone({
    setHeaders: req.headers.has('traceparent')
      ? {}
      : {
          traceparent: requestTraceparent,
        },
    withCredentials: true,
  });

  return next(newRequest).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && shouldLogBreakingHttpError(error, req.url)) {
          const responseTraceparent = error.headers.get('traceparent') ?? undefined;
          const requestId = getRequestId(error);
          loggingService
            .logBreakingError({
              category: 'http',
              data: {
                errorCode: extractServerErrorCode(error.error),
                requestId: requestId?.value,
                requestIdSource: requestId?.source,
                requestTraceparent,
                responseServerTiming: error.headers.get('server-timing') ?? undefined,
                responseTraceparent,
                retryAfter: error.headers.get('retry-after') ?? undefined,
                spanId,
                status: error.status,
                statusText: error.statusText,
                method: req.method,
                breadcrumbs: requestBreadcrumbs,
                feature: snapshot.feature,
                normalizedRoute: snapshot.normalizedRoute,
                operationName: snapshot.operationName,
                traceId: snapshot.traceId,
                url: req.urlWithParams,
              },
              error,
              message: `Client breaking HTTP failure: ${error.status} on ${req.method} ${req.url}`,
              source: 'credentials-interceptor',
            })
            .subscribe();
        }
      },
    }),
  );
}

function extractServerErrorCode(errorBody: unknown): string | undefined {
  if (!errorBody || typeof errorBody !== 'object' || Array.isArray(errorBody)) {
    return undefined;
  }

  const record = errorBody as Record<string, unknown>;
  const candidate = record['errorCode'] ?? record['code'];

  if (typeof candidate === 'string') {
    return candidate;
  }

  if (typeof candidate === 'number') {
    return String(candidate);
  }

  return undefined;
}

function getRequestId(response: HttpErrorResponse): { source: string; value: string } | undefined {
  const headerCandidates = ['request-id', 'x-correlation-id', 'x-request-id'];

  for (const headerName of headerCandidates) {
    const value = response.headers.get(headerName);
    if (value) {
      return {
        source: headerName,
        value,
      };
    }
  }

  return undefined;
}

function shouldLogBreakingHttpError(error: HttpErrorResponse, requestUrl: string): boolean {
  if (requestUrl.includes('/logs')) {
    return false;
  }

  if (error.status === 401 || error.status === 403) {
    return false;
  }

  return (
    error.status === 0 ||
    error.status === 408 ||
    error.status === 413 ||
    error.status === 414 ||
    error.status === 429 ||
    error.status >= 500
  );
}
