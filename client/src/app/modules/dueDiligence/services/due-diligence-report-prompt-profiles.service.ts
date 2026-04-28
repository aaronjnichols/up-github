import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import {
  DueDiligencePromptCreateRequest,
  DueDiligencePromptViewModel,
  DueDiligenceReportPromptProfileSubmission,
  DueDiligenceReportPromptProfileSummaryViewModel,
  DueDiligenceReportPromptProfileViewModel,
} from '../viewmodels/due-diligence-report-prompt-profile';

@Injectable({
  providedIn: 'root',
})
export class DueDiligenceReportPromptProfilesService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/duediligence/reportpromptprofiles`;

  getActiveProfiles() {
    return this.http.get<DueDiligenceReportPromptProfileSummaryViewModel[]>(
      `${this.apiUrl}/active`,
    );
  }

  getAllProfiles() {
    return this.http.get<DueDiligenceReportPromptProfileViewModel[]>(this.apiUrl);
  }

  createProfile(submission: DueDiligenceReportPromptProfileSubmission) {
    return this.http.post<DueDiligenceReportPromptProfileViewModel>(this.apiUrl, submission);
  }

  updateProfile(id: number, submission: DueDiligenceReportPromptProfileSubmission) {
    return this.http.put<DueDiligenceReportPromptProfileViewModel>(
      `${this.apiUrl}/${id}`,
      submission,
    );
  }

  getLatestPrompts(profileId: number) {
    return this.http.get<DueDiligencePromptViewModel[]>(`${this.apiUrl}/${profileId}/prompts`);
  }

  createPrompt(profileId: number, request: DueDiligencePromptCreateRequest) {
    return this.http.post<DueDiligencePromptViewModel>(
      `${this.apiUrl}/${profileId}/prompts`,
      request,
    );
  }
}
