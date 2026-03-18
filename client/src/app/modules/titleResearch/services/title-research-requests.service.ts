import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import {
  TitleResearchPromptCreateRequest,
  TitleResearchPromptViewModel,
} from '../viewmodels/title-research-prompt';
import {
  TitleResearchFileReviewUpdateRequest,
  TitleResearchFileReviewViewModel,
  TitleResearchRequestSubmission,
  TitleResearchRequestSummaryViewModel,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';

@Injectable({
  providedIn: 'root',
})
export class TitleResearchRequestsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/titleresearch/requests`;
  private readonly promptsApiUrl = `${environment.apiUrl}/titleresearch/prompts`;

  getAll() {
    return this.http.get<TitleResearchRequestSummaryViewModel[]>(this.apiUrl);
  }

  getById(id: number) {
    return this.http.get<TitleResearchRequestViewModel>(`${this.apiUrl}/${id}`);
  }

  retry(requestId: number) {
    return this.http.post<TitleResearchRequestViewModel>(`${this.apiUrl}/${requestId}/retry`, {});
  }

  retryFile(requestId: number, requestSetId: number, fileId: number) {
    return this.http.post<TitleResearchRequestViewModel>(
      `${this.apiUrl}/${requestId}/sets/${requestSetId}/files/${fileId}/retry`,
      {},
    );
  }

  create(submission: TitleResearchRequestSubmission, filesByKey: Record<string, File>) {
    const formData = new FormData();
    formData.append('request', JSON.stringify(submission));

    for (const [fileKey, file] of Object.entries(filesByKey)) {
      formData.append(fileKey, file, file.name);
    }

    return this.http.post<TitleResearchRequestViewModel>(this.apiUrl, formData);
  }

  downloadFile(requestId: number, fileId: number) {
    return this.http.get(`${this.apiUrl}/${requestId}/files/${fileId}/download`, {
      observe: 'response',
      responseType: 'blob',
    });
  }

  downloadRequestRunbook(requestId: number) {
    return this.http.get(`${this.apiUrl}/${requestId}/runbook`, {
      observe: 'response',
      responseType: 'blob',
    });
  }

  downloadSetRunbook(requestId: number, requestSetId: number) {
    return this.http.get(`${this.apiUrl}/${requestId}/sets/${requestSetId}/runbook`, {
      observe: 'response',
      responseType: 'blob',
    });
  }

  getFileReview(requestId: number, requestSetId: number, fileId: number) {
    return this.http.get<TitleResearchFileReviewViewModel>(
      `${this.apiUrl}/${requestId}/sets/${requestSetId}/files/${fileId}/review`,
    );
  }

  saveFileReview(
    requestId: number,
    requestSetId: number,
    fileId: number,
    request: TitleResearchFileReviewUpdateRequest,
  ) {
    return this.http.put<TitleResearchFileReviewViewModel>(
      `${this.apiUrl}/${requestId}/sets/${requestSetId}/files/${fileId}/review`,
      request,
    );
  }

  completeFileReview(requestId: number, requestSetId: number, fileId: number) {
    return this.http.post<TitleResearchFileReviewViewModel>(
      `${this.apiUrl}/${requestId}/sets/${requestSetId}/files/${fileId}/review/complete`,
      {},
    );
  }

  getLatestPrompts() {
    return this.http.get<TitleResearchPromptViewModel[]>(this.promptsApiUrl);
  }

  createPrompt(request: TitleResearchPromptCreateRequest) {
    return this.http.post<TitleResearchPromptViewModel>(this.promptsApiUrl, request);
  }
}
