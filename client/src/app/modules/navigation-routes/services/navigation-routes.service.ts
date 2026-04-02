import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { NavigationRouteManagementViewModel, NavigationRouteSubmission } from '../viewmodels';

@Injectable({
  providedIn: 'root',
})
export class NavigationRoutesService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly apiUrl = `${environment.apiUrl}/navigation-routes`;

  getNavigationRoutes() {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.Route.LoadAll',
      'navigation-routes',
    );
    return this.http.get<NavigationRouteManagementViewModel[]>(this.apiUrl);
  }

  getNavigationRouteById(id: number) {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.Route.Load',
      'navigation-routes',
    );
    return this.http.get<NavigationRouteManagementViewModel>(`${this.apiUrl}/${id}`);
  }

  addNavigationRoute(route: NavigationRouteSubmission) {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.Route.Create',
      'navigation-routes',
    );
    return this.http.post<NavigationRouteManagementViewModel>(this.apiUrl, route);
  }

  updateNavigationRoute(id: number, route: NavigationRouteSubmission) {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.Route.Update',
      'navigation-routes',
    );
    return this.http.put<void>(`${this.apiUrl}/${id}`, route);
  }

  removeNavigationRoute(id: number) {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.Route.Delete',
      'navigation-routes',
    );
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
