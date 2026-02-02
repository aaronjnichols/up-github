import { HttpClient, HttpParams, httpResource } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Employee } from 'app/modules/projectReview/viewmodels/employee';
import { OutstandingARItem } from 'app/modules/projectReview/viewmodels/outstanding-ar';
import { environment } from '../../../../environments/environment';
import { Project } from '../viewmodels/project';

@Injectable({
  providedIn: 'root',
})
export class ProjectReviewService {
  private readonly http = inject(HttpClient);
  private readonly currentEmployeeNumber = signal<string | null>(null);
  private readonly currentProjectManager = signal<string | null>(null);

  private employeeParams = computed(() => {
    return this.currentEmployeeNumber()
      ? new HttpParams().set('projectManager', this.currentEmployeeNumber()!)
      : new HttpParams();
  });

  private projectManagerParams = computed(() => {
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

  getEmployeeNumber() {
    return this.currentEmployeeNumber();
  }

  setProjectManager(projectManager: string | null): void {
    this.currentProjectManager.set(projectManager);
  }

  getProjectManagerNumber() {
    return this.currentProjectManager();
  }

  getCurrentUserEmployeeNumber() {
    return this.http.get<string>(`${this.getRootUrl()}/employees/me`);
  }

  getProjectsForProjectManager(projectManager: string) {
    return this.http.get<Project[]>(`${this.getRootUrl()}/projects/${projectManager}`);
  }

  private getRootUrl(): string {
    return `${environment.apiUrl}/projectreview`;
  }
}
