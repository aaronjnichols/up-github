import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { FlattenedOrgCode } from 'app/modules/newProjects/viewmodels/org-code-flattened';
import { OrgCodeNode } from 'app/modules/newProjects/viewmodels/org-code-node';
import { ProjectSummaryWithProfitCenter } from 'app/modules/newProjects/viewmodels/project-summary';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class NewProjectsService {
  private readonly httpClient = inject(HttpClient);

  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  /**
   * Retrieves project summaries (both projects and proposals) for the specified date range.
   * @param startDate The start date of the range.
   * @param endDate The end date of the range.
   */
  getProjectSummariesForDateRange(
    startDate: Date,
    endDate: Date,
  ): Observable<ProjectSummaryWithProfitCenter[]> {
    return this.httpClient.get<ProjectSummaryWithProfitCenter[]>(
      `${this.apiBaseUrl}/new-projects?startDate=${startDate.getTime()}&endDate=${endDate.getTime()}`,
    );
  }

  /**
   * Retrieves the hierarchy of organization codes.
   */
  getOrgCodeHierarchy(): Observable<OrgCodeNode[]> {
    return this.httpClient.get<OrgCodeNode[]>(
      `${this.apiBaseUrl}/new-projects/org-codes-hierarchy`,
    );
  }

  /**
   * Retrieves the organization code tree structure.
   */
  getFlattenedOrgCodes(): Observable<FlattenedOrgCode[]> {
    return this.httpClient.get<FlattenedOrgCode[]>(
      `${this.apiBaseUrl}/new-projects/org-codes-flattened`,
    );
  }
}
