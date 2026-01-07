import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import type { DeployRequest, Deployment, PDQDevice, PDQPackage } from '../viewmodels/deployment';

@Injectable({
  providedIn: 'root',
})
export class SoftwareDeploymentService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/softwaredeployment`;

  /**
   * Search for packages by name
   * @param packageName The name or part of the name of the package
   */
  searchPackages(packageName: string) {
    return this.http.get<PDQPackage[]>(`${this.apiUrl}/packages/search`, {
      params: { packageName },
    });
  }

  /**
   * Search for computers by name
   * @param computerName The name or part of the name of the computer
   */
  searchComputers(computerName: string) {
    return this.http.get<PDQDevice[]>(`${this.apiUrl}/computers/search`, {
      params: { computerName },
    });
  }

  /**
   * Deploy a package to a target computer
   * @param request The deployment request details
   */
  deployPackage(request: DeployRequest) {
    return this.http.post<Deployment>(`${this.apiUrl}/deploy`, request);
  }

  /**
   * Get the deployment history
   * @param sinceTimeUTC Unix timestamp in milliseconds to fetch history from
   */
  getDeploymentHistory(sinceTimeUTC: number) {
    return this.http.get<Deployment[]>(`${this.apiUrl}/history`, {
      params: { sinceTimeUTC: sinceTimeUTC.toString() },
    });
  }
}
