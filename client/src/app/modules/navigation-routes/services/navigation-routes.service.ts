import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import { NavigationRouteManagementViewModel, NavigationRouteSubmission } from '../viewmodels';

@Injectable({
  providedIn: 'root',
})
export class NavigationRoutesService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/navigation-routes`;

  getNavigationRoutes() {
    return this.http.get<NavigationRouteManagementViewModel[]>(this.apiUrl);
  }

  getNavigationRouteById(id: number) {
    return this.http.get<NavigationRouteManagementViewModel>(`${this.apiUrl}/${id}`);
  }

  addNavigationRoute(route: NavigationRouteSubmission) {
    return this.http.post<NavigationRouteManagementViewModel>(this.apiUrl, route);
  }

  updateNavigationRoute(id: number, route: NavigationRouteSubmission) {
    return this.http.put<void>(`${this.apiUrl}/${id}`, route);
  }

  removeNavigationRoute(id: number) {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
