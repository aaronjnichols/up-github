import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import type { DueDiligenceReportRequestSubmission } from 'app/modules/dueDiligence/viewmodels/due-diligence-report-request';
import { environment } from 'environments/environment';

describe('DueDiligenceReportRequestsService', () => {
  let service: DueDiligenceReportRequestsService;
  let httpMock: HttpTestingController;
  const expectedUrl = `${environment.apiUrl}/duediligence/reportrequests`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        DueDiligenceReportRequestsService,
      ],
    });

    service = TestBed.inject(DueDiligenceReportRequestsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('create should POST to the correct endpoint', () => {
    const submission: DueDiligenceReportRequestSubmission = {
      files: [],
      projectName: 'Project',
      projectNumber: 'P-001',
      companyName: 'Company',
      drawnBy: 'JD',
      logoUrl: 'https://example.test/logo.png',
      mapScale: 0,
      includeReport: true,
      promptProfileId: 1,
      services: [],
    };

    service.create(submission).subscribe();

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(submission);
    req.flush({
      id: 1,
      ...submission,
      createdUtc: 1,
      createdBy: 'AHI\\test',
      modifiedUtc: 1,
      modifiedBy: 'AHI\\test',
      status: 'PENDING',
      promptProfileId: 1,
      promptProfileCode: 'DEFAULT',
      promptProfileName: 'Default Due Diligence',
    });
  });
});
