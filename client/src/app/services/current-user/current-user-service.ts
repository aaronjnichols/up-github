import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { UserNavViewModel } from 'app/services/current-user/viewmodels/user-nav-viewmodel';
import { UserViewModel } from 'app/services/current-user/viewmodels/user-viewmodel';
import { environment } from 'environments/environment';
import { Observable, shareReplay } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class CurrentUserService {
  private readonly http = inject(HttpClient);

  private apiBaseUrl = '';
  cachedUser?: Observable<UserViewModel>;

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  getUser() {
    if (!this.cachedUser) {
      this.cachedUser = this.http
        .get<UserViewModel>(`${this.apiBaseUrl}/users/current`)
        .pipe(shareReplay(1));
    }
    return this.cachedUser;
  }

  getUserNav() {
    return this.http.get<UserNavViewModel>(`${this.apiBaseUrl}/users/current/nav`);
  }
}
