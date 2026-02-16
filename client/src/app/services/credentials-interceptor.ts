import { HttpErrorResponse, HttpEvent, HttpHandlerFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { LoggingService } from 'app/services/logging/logging-service';
import { Observable, tap } from 'rxjs';

export function credentialsInterceptor(
  req: HttpRequest<unknown>,
  next: HttpHandlerFn,
): Observable<HttpEvent<unknown>> {
  const loggingService = inject(LoggingService);

  const newRequest = req.clone({
    withCredentials: true,
  });

  return next(newRequest).pipe(
    tap({
      error: (error: unknown) => {
        if (
          error instanceof HttpErrorResponse &&
          (error.status === 401 || error.status === 403) &&
          !req.url.includes('/api/log')
        ) {
          loggingService
            .log({
              level: 'error',
              message: `Client auth failure: ${error.status} on ${req.method} ${req.url}`,
              data: {
                status: error.status,
                statusText: error.statusText,
                url: req.url,
                method: req.method,
              },
            })
            .subscribe();
        }
      },
    }),
  );
}
