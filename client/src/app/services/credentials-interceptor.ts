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
                ...extractServerErrorContext(error.error),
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

function extractServerErrorContext(errorBody: unknown): Record<string, unknown> {
  if (typeof errorBody === 'string') {
    const serverErrorMessage = toTrimmedString(errorBody);
    if (!serverErrorMessage) {
      return {};
    }

    return {
      serverErrorMessage: truncate(serverErrorMessage, 4_000),
    };
  }

  if (!isRecord(errorBody)) {
    return {};
  }

  const nestedException = asRecord(errorBody['exception']);
  const serverErrorTitle =
    readFirstString(errorBody, ['title', 'error']) ??
    readFirstString(nestedException, ['title', 'error']);
  const serverErrorDetail =
    readFirstString(errorBody, ['detail', 'description']) ??
    readFirstString(nestedException, ['detail', 'description']);
  const serverErrorMessage =
    readFirstString(errorBody, ['message']) ??
    readFirstString(nestedException, ['message']) ??
    serverErrorDetail;
  const serverErrorType =
    readFirstString(errorBody, ['exceptionType', 'type']) ??
    readFirstString(nestedException, ['exceptionType', 'type']);
  const serverErrorTraceId =
    readFirstString(errorBody, ['traceId', 'requestId', 'correlationId']) ??
    readFirstString(nestedException, ['traceId', 'requestId', 'correlationId']);
  const serverErrorStackTrace =
    readFirstString(errorBody, ['stackTrace', 'stack']) ??
    readFirstString(nestedException, ['stackTrace', 'stack']);
  const serverValidationErrors = extractValidationErrors(errorBody['errors']);

  return {
    ...(serverErrorTitle ? { serverErrorTitle: truncate(serverErrorTitle, 1_000) } : {}),
    ...(serverErrorDetail ? { serverErrorDetail: truncate(serverErrorDetail, 4_000) } : {}),
    ...(serverErrorMessage ? { serverErrorMessage: truncate(serverErrorMessage, 4_000) } : {}),
    ...(serverErrorType ? { serverErrorType: truncate(serverErrorType, 500) } : {}),
    ...(serverErrorTraceId ? { serverErrorTraceId: truncate(serverErrorTraceId, 500) } : {}),
    ...(serverErrorStackTrace
      ? { serverErrorStackTrace: truncate(serverErrorStackTrace, 8_000) }
      : {}),
    ...(serverValidationErrors
      ? { serverValidationErrors: truncate(serverValidationErrors, 4_000) }
      : {}),
  };
}

function extractValidationErrors(value: unknown): string | undefined {
  if (!isRecord(value)) {
    return undefined;
  }

  const entries = Object.entries(value).flatMap(([field, messages]) => {
    if (Array.isArray(messages)) {
      const normalizedMessages = messages
        .map((message) => toTrimmedString(message))
        .filter((message): message is string => !!message);
      if (normalizedMessages.length > 0) {
        return [`${field}: ${normalizedMessages.join(' | ')}`];
      }
    }

    const message = toTrimmedString(messages);
    if (message) {
      return [`${field}: ${message}`];
    }

    return [];
  });

  if (entries.length === 0) {
    return undefined;
  }

  return entries.join(' || ');
}

function readFirstString(
  record: Record<string, unknown> | undefined,
  keys: string[],
): string | undefined {
  if (!record) {
    return undefined;
  }

  for (const key of keys) {
    const value = toTrimmedString(record[key]);
    if (value) {
      return value;
    }
  }

  return undefined;
}

function toTrimmedString(value: unknown): string | undefined {
  if (typeof value === 'string') {
    const trimmed = value.trim();
    return trimmed.length > 0 ? trimmed : undefined;
  }

  if (typeof value === 'number' || typeof value === 'boolean') {
    return String(value);
  }

  return undefined;
}

function truncate(value: string, maxLength: number): string {
  if (value.length <= maxLength) {
    return value;
  }

  return `${value.slice(0, maxLength)}...`;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return !!value && typeof value === 'object' && !Array.isArray(value);
}

function asRecord(value: unknown): Record<string, unknown> | undefined {
  if (!isRecord(value)) {
    return undefined;
  }

  return value;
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
