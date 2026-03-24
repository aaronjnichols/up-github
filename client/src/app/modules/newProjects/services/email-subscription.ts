import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  CreateEmailSubscriptionRequest,
  EmailSubscriptionViewModel,
  UpdateEmailSubscriptionRequest,
} from 'app/modules/newProjects/viewmodels/email-subscription';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class EmailSubscriptionService {
  private readonly httpClient = inject(HttpClient);

  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  private get baseUrl(): string {
    return `${this.apiBaseUrl}/new-projects/subscriptions`;
  }

  getSubscriptions(): Observable<EmailSubscriptionViewModel[]> {
    return this.httpClient.get<EmailSubscriptionViewModel[]>(this.baseUrl);
  }

  create(request: CreateEmailSubscriptionRequest): Observable<EmailSubscriptionViewModel> {
    return this.httpClient.post<EmailSubscriptionViewModel>(this.baseUrl, request);
  }

  update(
    id: number,
    request: UpdateEmailSubscriptionRequest,
  ): Observable<EmailSubscriptionViewModel> {
    return this.httpClient.put<EmailSubscriptionViewModel>(`${this.baseUrl}/${id}`, request);
  }

  toggle(id: number): Observable<EmailSubscriptionViewModel> {
    return this.httpClient.patch<EmailSubscriptionViewModel>(`${this.baseUrl}/${id}/toggle`, {});
  }

  delete(id: number): Observable<void> {
    return this.httpClient.delete<void>(`${this.baseUrl}/${id}`);
  }
}
