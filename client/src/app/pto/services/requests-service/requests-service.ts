import { formatDate } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { environment } from '../../../../environments/environment';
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

  getAllScheduledRequests() {
    return this.http.get<PTORequest[]>(`${this.apiBaseUrl}/pto/request/all`);
  }

  getRequestById(id: number) {
    return this.http.get<PTORequest>(`${this.apiBaseUrl}/pto/request/${id}`);
  }

  getLastRequestById(id: number) {
    return this.http.get<PTORequest>(`${this.apiBaseUrl}/pto/request/latest/${id}`);
  }

  getApprovedUpcomingEmployeeRequests(id: string) {
    return this.http.get<PTORequest[]>(`${this.apiBaseUrl}/pto/request/approved/${id}`);
  }

  getPendingUpcomingEmployeeRequests(id: string) {
    return this.http.get<PTORequest[]>(`${this.apiBaseUrl}/pto/request/pending/${id}`);
  }

  getApprovedUpcomingEmployeesRequests(ids: string[]) {
    return this.http.post<PTORequest[]>(`${this.apiBaseUrl}/pto/request/approved`, ids);
  }

  getPendingUpcomingEmployeesRequests(ids: string[]) {
    return this.http.post<PTORequest[]>(`${this.apiBaseUrl}/pto/request/pending`, ids);
  }

  getPTOUsedYTD(id: string) {
    return this.http.get<PTOHistory[]>(`${this.apiBaseUrl}/pto/request/ytd/${id}`);
  }

  getPTOUsedYTDs(ids: string[]) {
    return this.http.post<PTOHistory[]>(`${this.apiBaseUrl}/pto/request/ytd`, ids);
  }

  addPTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/request/add`, request);
  }

  updatePTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/request/update/${request.id}`, request);
  }

  approvePTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/request/approve/${request.id}`, request);
  }

  denyPTORequest(request: PTORequest) {
    return this.http.post(`${this.apiBaseUrl}/pto/request/deny/${request.id}`, request);
  }

  deletePTORequest(id: number) {
    return this.http.post(`${this.apiBaseUrl}/pto/request/delete/${id}`, null);
  }

  getPTOHolidays() {
    return this.http.get<PTOHoliday[]>(`${this.apiBaseUrl}/pto/holiday`);
  }

  downloadRequest(request: PTORequest) {
    return this.http
      .get(`${this.apiBaseUrl}/pto/request/download/${request.id}`, {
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
}
