import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import {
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

  getAll() {
    return this.http.get<TitleResearchRequestSummaryViewModel[]>(this.apiUrl);
  }

  getById(id: number) {
    return this.http.get<TitleResearchRequestViewModel>(`${this.apiUrl}/${id}`);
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
}
