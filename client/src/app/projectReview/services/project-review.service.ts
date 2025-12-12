import { HttpParams, httpResource } from '@angular/common/http';
import { computed, Injectable, signal } from '@angular/core';
import { environment } from '../../../environments/environment';
import { Employee } from '../viewmodels/employee';
import { OutstandingARItem } from '../viewmodels/outstanding-ar';

@Injectable({
  providedIn: 'root',
})
export class ProjectReviewService {
  private readonly currentEmployeeNumber = signal<string | null>(null);
  private readonly currentProjectManager = signal<string | null>(null);

  employeeParams = computed(() => {
    return this.currentEmployeeNumber()
      ? new HttpParams().set('projectManager', this.currentEmployeeNumber()!)
      : new HttpParams();
  });

  projectManagerParams = computed(() => {
    return this.currentProjectManager()
      ? new HttpParams().set('projectManager', this.currentProjectManager()!)
      : new HttpParams();
  });

  arAlerts = httpResource<OutstandingARItem[]>(() => {
    return {
      url: `${this.getRootUrl()}/outstandingar/alerts`,
      params: this.projectManagerParams(),
    };
  });

  projectManagers = httpResource<Employee[]>(() => {
    return {
      url: `${this.getRootUrl()}/employees/project-managers`,
      params: this.employeeParams(),
    };
  });

  setEmployeeNumber(employeeNumber: string | null): void {
    this.currentEmployeeNumber.set(employeeNumber);
  }

  setProjectManager(projectManager: string | null): void {
    this.currentProjectManager.set(projectManager);
  }

  private getRootUrl(): string {
    return `${environment.apiUrl}/projectreview`;
  }
}
