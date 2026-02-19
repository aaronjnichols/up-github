import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';

describe('RequestsService', () => {
  let service: RequestsService;
  let httpTestingController: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    });
    service = TestBed.inject(RequestsService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  it('should create', () => {
    expect(service).toBeTruthy();
  });

  it('should call approved multi endpoint with GET, ids query params, and self scope by default', () => {
    service.getApprovedUpcomingEmployeesRequests(['123', '456']).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/approved') && req.method === 'GET',
    );
    expect(request.request.params.getAll('ids')).toEqual(['123', '456']);
    expect(request.request.params.get('scope')).toBe('self');
    request.flush([]);
  });

  it('should call pending multi endpoint with GET, ids query params, and team scope when provided', () => {
    service.getPendingUpcomingEmployeesRequests(['123', '456'], 'team').subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/pending') && req.method === 'GET',
    );
    expect(request.request.params.getAll('ids')).toEqual(['123', '456']);
    expect(request.request.params.get('scope')).toBe('team');
    request.flush([]);
  });

  it('should call pending multi endpoint with GET, ids query params, and self scope by default', () => {
    service.getPendingUpcomingEmployeesRequests(['123', '456']).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/pending') && req.method === 'GET',
    );
    expect(request.request.params.getAll('ids')).toEqual(['123', '456']);
    expect(request.request.params.get('scope')).toBe('self');
    request.flush([]);
  });

  it('should call ytd multi endpoint with GET, ids query params, and self scope by default', () => {
    service.getPTOUsedYTDs(['123', '456']).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/ytd') && req.method === 'GET',
    );
    expect(request.request.params.getAll('ids')).toEqual(['123', '456']);
    expect(request.request.params.get('scope')).toBe('self');
    request.flush([]);
  });
});
