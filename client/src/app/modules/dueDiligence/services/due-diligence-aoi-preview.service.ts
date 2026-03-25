import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  DueDiligenceAoiPreviewRequest,
  DueDiligenceAoiPreviewResponse,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-aoi-preview';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class DueDiligenceAoiPreviewService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/duediligence/aoi/preview`;

  preview(request: DueDiligenceAoiPreviewRequest) {
    return this.http.post<DueDiligenceAoiPreviewResponse>(this.apiUrl, request);
  }
}
