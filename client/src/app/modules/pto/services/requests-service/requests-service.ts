import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';
import { environment } from 'environments/environment';
import { PTOCalendarData } from '../../viewmodels/pto-calendar-data';

type RequestScope = 'self' | 'team' | 'director';
type PTOEmployeeIdsRequest = {
  ids: string[];
  scope: RequestScope;
};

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

  getApprovedUpcomingEmployeesRequests(ids: string[], scope: RequestScope = 'self') {
    return this.http.post<PTORequest[]>(
      `${this.apiBaseUrl}/pto/requests/approved`,
      this.createIdsBody(ids, scope),
    );
  }

  getPendingUpcomingEmployeesRequests(ids: string[], scope: RequestScope = 'self') {
    return this.http.post<PTORequest[]>(
      `${this.apiBaseUrl}/pto/requests/pending`,
      this.createIdsBody(ids, scope),
    );
  }

  getPTOUsedYTDs(ids: string[], scope: RequestScope = 'self') {
    return this.http.post<PTOHistory[]>(
      `${this.apiBaseUrl}/pto/requests/ytd`,
      this.createIdsBody(ids, scope),
    );
  }

  addPTORequest(request: PTORequest, files: File[] = [], createOutlookEvent = true) {
    const formData = new FormData();
    formData.append('request', JSON.stringify(request));
    formData.append('createOutlookEvent', `${createOutlookEvent}`);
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

  private createIdsBody(ids: string[], scope: RequestScope): PTOEmployeeIdsRequest {
    return {
      ids,
      scope,
    };
  }
}
