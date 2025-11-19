import { formatDate } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { environment } from '../../../../environments/environment';
import { FileAttachmentViewModel } from '../../../services/files/viewmodels/file-attachment';
import { PTOHistory } from '../../viewmodels/pto-history';
import { PTOHoliday } from '../../viewmodels/pto-holiday';
import { PTORequest } from '../../viewmodels/pto-request';

@Injectable({
  providedIn: 'root',
})
export class RequestsService {
  private readonly http = inject(HttpClient);

  parameters = signal<string[]>([]);

  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  getRequestById(id: number) {
    return this.http.get<PTORequest>(`${this.apiBaseUrl}/pto/requests/${id}`);
  }

  getAttachmentsById(id: number) {
    return this.http.get<FileAttachmentViewModel[]>(
      `${this.apiBaseUrl}/pto/requests/attachments/${id}`,
    );
  }

  getAllScheduledRequests() {
    return this.http.get<PTORequest[]>(`${this.apiBaseUrl}/pto/requests`);
  }

  getApprovedUpcomingEmployeeRequests(id: string) {
    return this.http.get<PTORequest[]>(`${this.apiBaseUrl}/pto/requests/approved/${id}`);
  }

  getPendingUpcomingEmployeeRequests(id: string) {
    return this.http.get<PTORequest[]>(`${this.apiBaseUrl}/pto/requests/pending/${id}`);
  }

  getApprovedUpcomingEmployeesRequests(ids: string[]) {
    return this.http.post<PTORequest[]>(`${this.apiBaseUrl}/pto/requests/approved`, ids);
  }

  getPendingUpcomingEmployeesRequests(ids: string[]) {
    return this.http.post<PTORequest[]>(`${this.apiBaseUrl}/pto/requests/pending`, ids);
  }

  getPTOUsedYTD(id: string) {
    return this.http.get<PTOHistory[]>(`${this.apiBaseUrl}/pto/requests/ytd/${id}`);
  }

  getPTOUsedYTDs(ids: string[]) {
    return this.http.post<PTOHistory[]>(`${this.apiBaseUrl}/pto/requests/ytd`, ids);
  }

  addPTORequest(request: PTORequest, files: File[] = []) {
    const formData = new FormData();
    formData.append('request', JSON.stringify(request));
    for (const file of files) {
      formData.append('files', file);
    }
    return this.http.post<PTORequest>(`${this.apiBaseUrl}/pto/requests/add`, formData);
  }

  updatePTORequest(
    request: PTORequest,
    files: File[] = [],
    filesToKeep: FileAttachmentViewModel[] = [],
  ) {
    const formData = new FormData();
    formData.append('request', JSON.stringify(request));
    for (const file of files) {
      formData.append('files', file);
    }
    for (const file of filesToKeep) {
      formData.append('existingFileNames', file.fileName);
    }
    return this.http.put<PTORequest>(`${this.apiBaseUrl}/pto/requests/${request.id}`, formData);
  }

  approvePTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/requests/${request.id}/approve`, request);
  }

  denyPTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/requests/${request.id}/deny`, request);
  }

  downloadRequest(request: PTORequest) {
    return this.http
      .get(`${this.apiBaseUrl}/pto/requests/${request.id}/download`, {
        responseType: 'blob',
      })
      .subscribe((blob) => {
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `${request.firstName} ${request.lastName} PTO- ${formatDate(request.startDate, 'yyyy-MM-dd', 'en-US')}.ics`;
        a.click();
        window.URL.revokeObjectURL(url);
      });
  }

  getPTOHolidays() {
    return this.http.get<PTOHoliday[]>(`${this.apiBaseUrl}/pto/holidays`);
  }

  canUserAccessRequest(requestId: number) {
    return this.http.get<boolean>(`${this.apiBaseUrl}/pto/${requestId}`);
  }
}
