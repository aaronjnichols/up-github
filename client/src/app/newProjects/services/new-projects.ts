import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ProjectSummary } from '../viewmodels/project-summary';

@Injectable({
  providedIn: 'root',
})
export class NewProjectsService {
  private readonly httpClient = inject(HttpClient);

  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  getProjectSummariesForDateRange(startDate: Date, endDate: Date): Observable<ProjectSummary[]> {
    return this.httpClient.get<ProjectSummary[]>(
      `${this.apiBaseUrl}/new-projects?startDate=${startDate.getTime()}&endDate=${endDate.getTime()}`,
    );
  }
}
