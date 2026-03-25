import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  DueDiligenceChatRequest,
  DueDiligenceChatResponse,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-chat';
import { DueDiligenceViewerResponse } from 'app/modules/dueDiligence/viewmodels/due-diligence-viewer';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class DueDiligenceViewerService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/duediligence/reportrequests`;

  getViewer(id: number) {
    return this.http.get<DueDiligenceViewerResponse>(`${this.apiUrl}/${id}/viewer`);
  }

  chat(id: number, request: DueDiligenceChatRequest) {
    return this.http.post<DueDiligenceChatResponse>(`${this.apiUrl}/${id}/chat`, request);
  }
}
