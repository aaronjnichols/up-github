import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FeedbackService } from 'app/modules/feedback/services/feedback.service';
import { FeedbackSubmission } from 'app/modules/feedback/viewmodels/feedback-submission';
import { environment } from 'environments/environment';

describe('FeedbackService', () => {
  let service: FeedbackService;
  let httpMock: HttpTestingController;
  const expectedUrl = `${environment.apiUrl}/feedback`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        FeedbackService,
      ],
    });
    service = TestBed.inject(FeedbackService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('submitFeedback', () => {
    it('should submit feedback to the correct endpoint', () => {
      const mockFeedback: FeedbackSubmission = {
        feedback: 'This is test feedback',
      };

      service.submitFeedback(mockFeedback).subscribe();

      const req = httpMock.expectOne(expectedUrl);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(mockFeedback);
      req.flush(null);
    });

    it('should send feedback with correct headers', () => {
      const mockFeedback: FeedbackSubmission = {
        feedback: 'Test feedback with headers',
      };

      service.submitFeedback(mockFeedback).subscribe();

      const req = httpMock.expectOne(expectedUrl);
      expect(req.request.headers.has('Content-Type')).toBeFalsy();
      req.flush(null);
    });

    it('should handle successful submission', (done) => {
      const mockFeedback: FeedbackSubmission = {
        feedback: 'Successful submission test',
      };

      service.submitFeedback(mockFeedback).subscribe({
        next: (result) => {
          expect(result).toBeNull();
          done();
        },
        error: () => fail('should have succeeded'),
      });

      const req = httpMock.expectOne(expectedUrl);
      req.flush(null);
    });

    it('should handle server error (500)', (done) => {
      const mockFeedback: FeedbackSubmission = {
        feedback: 'Error test',
      };

      service.submitFeedback(mockFeedback).subscribe({
        next: () => fail('should have failed'),
        error: (error) => {
          expect(error.status).toBe(500);
          expect(error.statusText).toBe('Internal Server Error');
          done();
        },
      });

      const req = httpMock.expectOne(expectedUrl);
      req.flush('Server error', { status: 500, statusText: 'Internal Server Error' });
    });

    it('should handle client error (400)', (done) => {
      const mockFeedback: FeedbackSubmission = {
        feedback: 'Bad request',
      };

      service.submitFeedback(mockFeedback).subscribe({
        next: () => fail('should have failed'),
        error: (error) => {
          expect(error.status).toBe(400);
          done();
        },
      });

      const req = httpMock.expectOne(expectedUrl);
      req.flush('Bad request', { status: 400, statusText: 'Bad Request' });
    });

    it('should handle network error', (done) => {
      const mockFeedback: FeedbackSubmission = {
        feedback: 'Network error test',
      };

      service.submitFeedback(mockFeedback).subscribe({
        next: () => fail('should have failed'),
        error: (error) => {
          expect(error.error.type).toBe('Network error');
          done();
        },
      });

      const req = httpMock.expectOne(expectedUrl);
      req.error(new ErrorEvent('Network error'));
    });

    it('should handle empty feedback', () => {
      const mockFeedback: FeedbackSubmission = {
        feedback: '',
      };

      service.submitFeedback(mockFeedback).subscribe();

      const req = httpMock.expectOne(expectedUrl);
      expect(req.request.body.feedback).toBe('');
      req.flush(null);
    });

    it('should handle very long feedback text', () => {
      const longFeedback = 'A'.repeat(10000);
      const mockFeedback: FeedbackSubmission = {
        feedback: longFeedback,
      };

      service.submitFeedback(mockFeedback).subscribe();

      const req = httpMock.expectOne(expectedUrl);
      expect(req.request.body.feedback.length).toBe(10000);
      req.flush(null);
    });

    it('should construct URL with environment apiUrl', () => {
      const mockFeedback: FeedbackSubmission = {
        feedback: 'URL test',
      };

      service.submitFeedback(mockFeedback).subscribe();

      const req = httpMock.expectOne((request) => {
        return request.url === expectedUrl && request.method === 'POST';
      });
      expect(req).toBeTruthy();
      req.flush(null);
    });
  });
});
