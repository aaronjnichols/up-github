import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { environment } from 'environments/environment';
import { RoleSubmission, RoleViewModel } from '../viewmodels';

@Injectable({
  providedIn: 'root',
})
export class RolesService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/roles`;

  getRoles() {
    return this.http.get<RoleViewModel[]>(this.apiUrl);
  }

  getNavigationRoutes() {
    return this.http.get<NavigationRouteViewModel[]>(`${this.apiUrl}/navigation-routes`);
  }

  getRoleById(id: number) {
    return this.http.get<RoleViewModel>(`${this.apiUrl}/${id}`);
  }

  addRole(role: RoleSubmission) {
    return this.http.post<RoleViewModel>(this.apiUrl, role);
  }

  updateRole(id: number, role: RoleSubmission) {
    return this.http.put<void>(`${this.apiUrl}/${id}`, role);
  }

  removeRole(id: number) {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
