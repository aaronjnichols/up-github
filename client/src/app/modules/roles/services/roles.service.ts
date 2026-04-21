import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { RoleSubmission, RoleViewModel } from '../viewmodels';

@Injectable({
  providedIn: 'root',
})
export class RolesService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly apiUrl = `${environment.apiUrl}/roles`;

  getRoles() {
    this.telemetryContextService.setOperationContext('Roles.Role.LoadAll', 'roles');
    return this.http.get<RoleViewModel[]>(this.apiUrl);
  }

  getNavigationRoutes() {
    this.telemetryContextService.setOperationContext('Roles.Route.LoadAll', 'roles');
    return this.http.get<NavigationRouteViewModel[]>(`${this.apiUrl}/navigation-routes`);
  }

  getRoleById(id: number) {
    this.telemetryContextService.setOperationContext('Roles.Role.Load', 'roles');
    return this.http.get<RoleViewModel>(`${this.apiUrl}/${id}`);
  }

  addRole(role: RoleSubmission) {
    this.telemetryContextService.setOperationContext('Roles.Role.Create', 'roles');
    return this.http.post<RoleViewModel>(this.apiUrl, role);
  }

  updateRole(id: number, role: RoleSubmission) {
    this.telemetryContextService.setOperationContext('Roles.Role.Update', 'roles');
    return this.http.put<void>(`${this.apiUrl}/${id}`, role);
  }

  removeRole(id: number) {
    this.telemetryContextService.setOperationContext('Roles.Role.Delete', 'roles');
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
