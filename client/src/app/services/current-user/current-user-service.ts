import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ToastService } from 'app/components/toast/toast.service';
import { UserNavViewModel } from 'app/services/current-user/viewmodels/user-nav-viewmodel';
import { UserViewModel } from 'app/services/current-user/viewmodels/user-viewmodel';
import { environment } from 'environments/environment';
import { catchError, Observable, retry, shareReplay, switchMap, throwError } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class CurrentUserService {
  private readonly http = inject(HttpClient);
  private readonly toastService = inject(ToastService);
  private readonly apiBaseUrl = environment.apiUrl;
  private cachedUser?: Observable<UserViewModel>;

  getUser() {
    if (!this.cachedUser) {
      this.cachedUser = this.http
        .get<UserViewModel>(`${this.apiBaseUrl}/users/current`)
        .pipe(retry({ count: 2 }))
        .pipe(
          catchError((error: unknown) => {
            this.cachedUser = undefined;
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
