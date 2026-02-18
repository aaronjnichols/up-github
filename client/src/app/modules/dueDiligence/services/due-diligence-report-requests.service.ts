import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import {
  DueDiligenceReportRequestSubmission,
  DueDiligenceReportRequestViewModel,
} from '../viewmodels/due-diligence-report-request';

@Injectable({
  providedIn: 'root',
})
export class DueDiligenceReportRequestsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/duediligence/reportrequests`;

  getAll() {
    return this.http.get<DueDiligenceReportRequestViewModel[]>(this.apiUrl);
  }

  getById(id: number) {
    return this.http.get<DueDiligenceReportRequestViewModel>(`${this.apiUrl}/${id}`);
  }

  create(submission: DueDiligenceReportRequestSubmission) {
    return this.http.post<DueDiligenceReportRequestViewModel>(this.apiUrl, submission);
  }
}
