import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';
import { environment } from 'environments/environment';
import { PTOCalendarData } from '../../viewmodels/pto-calendar-data';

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

  // Retrieves all downstream calendar events, for Director+ roles only
  loadAllDownstreamEvents(ids: string[]) {
    return {
      url: this.http.get<PTOCalendarData[]>(`${this.apiBaseUrl}/pto/requests/downstream`),
      params: ids,
    };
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
    return this.http.post<PTORequest>(`${this.apiBaseUrl}/pto/requests`, formData);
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
    if (filesToKeep.length === 0) {
      formData.append('existingFileNames', '');
    } else {
      for (const file of filesToKeep) {
        formData.append('existingFileNames', file.fileName);
      }
    }
    return this.http.put<PTORequest>(`${this.apiBaseUrl}/pto/requests/${request.id}`, formData);
  }

  approvePTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/requests/${request.id}/approve`, request);
  }

  denyPTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/requests/${request.id}/deny`, request);
  }

  getPTOHolidays() {
    return this.http.get<PTOHoliday[]>(`${this.apiBaseUrl}/pto/holidays`);
  }

  addAttendeeToEvent(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/requests/AddAttendee`, request);
  }
}
