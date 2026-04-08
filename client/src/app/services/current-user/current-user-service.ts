import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ToastService } from 'app/components/toast/toast.service';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { UserNavViewModel } from 'app/services/current-user/viewmodels/user-nav-viewmodel';
import { UserViewModel } from 'app/services/current-user/viewmodels/user-viewmodel';
import { environment } from 'environments/environment';
import { catchError, Observable, of, retry, shareReplay, switchMap, tap, throwError } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class CurrentUserService {
  private readonly applicationInsightsService = inject(ApplicationInsightsService);
  private readonly http = inject(HttpClient);
  private readonly toastService = inject(ToastService);
  private readonly apiBaseUrl = environment.apiUrl;
  private cachedUser?: Observable<UserViewModel>;
  private hasShownIdentityIssueToast = false;

  getUser() {
    if (!this.cachedUser) {
      const startedAt = performance.now();
      let retryCount = 0;

      this.cachedUser = this.http
        .get<UserViewModel>(`${this.apiBaseUrl}/users/current`)
        .pipe(
          retry({
            count: 2,
            delay: (_error, currentRetryCount) => {
              retryCount = currentRetryCount;
              return of(0);
            },
          }),
        )
        .pipe(
          tap((user) => {
            this.applicationInsightsService.trackOperationResult({
              durationMs: Math.round(performance.now() - startedAt),
              feature: 'authentication',
              operationName: 'CurrentUser.Load',
              retryCount,
              success: true,
            });
            if (!isResolvedUserId(user.id) && !this.hasShownIdentityIssueToast) {
              this.hasShownIdentityIssueToast = true;
              this.toastService.warning(
                'Microsoft Identity Issue',
                'We could not fully resolve your Microsoft Graph Identity. Please try refreshing and contact support if this issue persists.',
              );
            }
          }),
        )
        .pipe(
          catchError((error: unknown) => {
            this.cachedUser = undefined;
            this.applicationInsightsService.trackOperationResult({
              durationMs: Math.round(performance.now() - startedAt),
              errorCode: extractUserLoadErrorCode(error),
              feature: 'authentication',
              operationName: 'CurrentUser.Load',
              retryCount,
              success: false,
            });
            this.toastService.error(
              'Authentication Failed',
              'Please refresh the page and try again.',
            );
            return throwError(() => error);
          }),
        )
        .pipe(shareReplay(1));
    }
    return this.cachedUser;
  }

  getUserNav() {
    return this.getUser().pipe(
      switchMap(() => this.http.get<UserNavViewModel>(`${this.apiBaseUrl}/users/current/nav`)),
    );
  }
}

function extractUserLoadErrorCode(error: unknown): string | undefined {
  if (!error || typeof error !== 'object' || !('status' in error)) {
    return undefined;
  }

  const status = (error as { status?: unknown }).status;
  if (typeof status === 'number') {
    return `HTTP_${status}`;
  }

  return undefined;
}

function isResolvedUserId(value: string | null | undefined): boolean {
  return !!value && value.trim().length > 0;
}
