import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import {
  DueDiligenceServiceSubmission,
  DueDiligenceServiceViewModel,
} from '../viewmodels/due-diligence-service';

@Injectable({
  providedIn: 'root',
})
export class DueDiligenceServicesService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/duediligence/services`;

  getAllServices() {
    return this.http.get<DueDiligenceServiceViewModel[]>(this.apiUrl);
  }

  getServiceById(id: number) {
    return this.http.get<DueDiligenceServiceViewModel>(`${this.apiUrl}/${id}`);
  }

  createService(submission: DueDiligenceServiceSubmission) {
    return this.http.post<DueDiligenceServiceViewModel>(this.apiUrl, submission);
  }

  updateService(id: number, submission: DueDiligenceServiceSubmission) {
    return this.http.put<DueDiligenceServiceViewModel>(`${this.apiUrl}/${id}`, submission);
  }
}
