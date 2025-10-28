import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { UserNavViewModel } from './viewmodels/user-nav-viewmodel';
import { UserViewModel } from './viewmodels/user-viewmodel';

@Injectable({
  providedIn: 'root',
})
export class CurrentUserService {
  private readonly http = inject(HttpClient);

  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  getUser() {
    // add caching
    return this.http.get<UserViewModel>(`${this.apiBaseUrl}/users/current`);
  }

  getUserNav() {
    return this.http.get<UserNavViewModel>(`${this.apiBaseUrl}/users/current/nav`);
  }
}
