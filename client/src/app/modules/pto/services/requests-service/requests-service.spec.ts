import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

describe('RequestsService', () => {
  let service: RequestsService;
  let httpTestingController: HttpTestingController;
  const requestPayload: PTORequest = {
    id: 1,
    employeeNumber: '12345',
    firstName: 'Test',
    lastName: 'User',
    email: 'test.user@atwell.com',
    supervisorNumber: '67890',
    supervisorFirstName: 'Supervisor',
    supervisorLastName: 'User',
    requestDate: 1735689600000,
    startDate: 1735776000000,
    endDate: 1735862400000,
    totalHours: 8,
    employeeNotes: 'note',
    isApproved: false,
    approvedBy: null,
    approvedDate: null,
    approvedNotes: null,
    isDeleted: false,
    deletedBy: null,
    deletedDate: null,
    deletedNotes: null,
  };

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

  it('should call approved multi endpoint with POST and self scope by default', () => {
    service.getApprovedUpcomingEmployeesRequests(['123', '456']).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/approved') && req.method === 'POST',
    );
    expect(request.request.body).toEqual({ ids: ['123', '456'], scope: 'self' });
    request.flush([]);
  });

  it('should call pending multi endpoint with POST and team scope when provided', () => {
    service.getPendingUpcomingEmployeesRequests(['123', '456'], 'team').subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/pending') && req.method === 'POST',
    );
    expect(request.request.body).toEqual({ ids: ['123', '456'], scope: 'team' });
    request.flush([]);
  });

  it('should call pending multi endpoint with POST and self scope by default', () => {
    service.getPendingUpcomingEmployeesRequests(['123', '456']).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/pending') && req.method === 'POST',
    );
    expect(request.request.body).toEqual({ ids: ['123', '456'], scope: 'self' });
    request.flush([]);
  });

  it('should call ytd multi endpoint with POST and self scope by default', () => {
    service.getPTOUsedYTDs(['123', '456']).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/ytd') && req.method === 'POST',
    );
    expect(request.request.body).toEqual({ ids: ['123', '456'], scope: 'self' });
    request.flush([]);
  });

  it('should call approved multi endpoint with POST and director scope when provided', () => {
    service.getApprovedUpcomingEmployeesRequests(['123', '456'], 'director').subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests/approved') && req.method === 'POST',
    );
    expect(request.request.body).toEqual({ ids: ['123', '456'], scope: 'director' });
    request.flush([]);
  });

  it('should append createOutlookEvent=true by default when adding a request', () => {
    service.addPTORequest(requestPayload).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests') && req.method === 'POST',
    );
    const formData = request.request.body as FormData;
    expect(formData.get('createOutlookEvent')).toBe('true');
    request.flush(requestPayload);
  });

  it('should append createOutlookEvent=false when explicitly disabled', () => {
    service.addPTORequest(requestPayload, [], false).subscribe();

    const request = httpTestingController.expectOne(
      (req) => req.url.endsWith('/pto/requests') && req.method === 'POST',
    );
    const formData = request.request.body as FormData;
    expect(formData.get('createOutlookEvent')).toBe('false');
    request.flush(requestPayload);
  });
});
