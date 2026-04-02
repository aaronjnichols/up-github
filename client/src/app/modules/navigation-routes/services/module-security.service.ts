import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';

export type ModuleSecurityGroupViewModel = {
  id: number;
  moduleCode: string;
  roleType: string;
  securityGroup: string;
  description: string | null;
  groupType: 'AD' | 'EntraDynamic';
  entraGroupId: string | null;
  isEnabled: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type ModuleSecurityGroupSubmission = {
  moduleCode: string;
  roleType: string;
  securityGroup: string;
  description: string | null;
  groupType: 'AD' | 'EntraDynamic';
  entraGroupId: string | null;
  isEnabled: boolean;
};

export type AvailableModule = {
  moduleCode: string;
  name: string;
  roleTypes: string[];
};

@Injectable({ providedIn: 'root' })
export class ModuleSecurityService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly baseUrl = `${environment.apiUrl}/navigation-routes/module-security`;

  getModuleSecurityGroups(): Observable<ModuleSecurityGroupViewModel[]> {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.SecurityGroup.LoadAll',
      'navigation-routes',
    );
    return this.http.get<ModuleSecurityGroupViewModel[]>(this.baseUrl);
  }

  getModuleSecurityGroup(id: number): Observable<ModuleSecurityGroupViewModel> {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.SecurityGroup.Load',
      'navigation-routes',
    );
    return this.http.get<ModuleSecurityGroupViewModel>(`${this.baseUrl}/${id}`);
  }

  createModuleSecurityGroup(
    submission: ModuleSecurityGroupSubmission,
  ): Observable<ModuleSecurityGroupViewModel> {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.SecurityGroup.Create',
      'navigation-routes',
    );
    return this.http.post<ModuleSecurityGroupViewModel>(this.baseUrl, submission);
  }

  updateModuleSecurityGroup(
    id: number,
    submission: ModuleSecurityGroupSubmission,
  ): Observable<void> {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.SecurityGroup.Update',
      'navigation-routes',
    );
    return this.http.put<void>(`${this.baseUrl}/${id}`, submission);
  }

  deleteModuleSecurityGroup(id: number): Observable<void> {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.SecurityGroup.Delete',
      'navigation-routes',
    );
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  getAvailableModules(): Observable<AvailableModule[]> {
    this.telemetryContextService.setOperationContext(
      'NavigationRoutes.Module.LoadAvailable',
      'navigation-routes',
    );
    return this.http.get<AvailableModule[]>(`${this.baseUrl}/modules`);
  }
}
