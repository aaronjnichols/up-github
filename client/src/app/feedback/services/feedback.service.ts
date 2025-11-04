import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { FeedbackSubmission } from '../viewmodels/feedback-submission';

@Injectable({
  providedIn: 'root',
})
export class FeedbackService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/feedback`;

  submitFeedback(submission: FeedbackSubmission) {
    return this.http.post<void>(this.apiUrl, submission);
  }
}
