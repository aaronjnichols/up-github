import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
import { DueDiligenceServiceSubmission } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';
import { environment } from 'environments/environment';

describe('DueDiligenceServicesService', () => {
  let service: DueDiligenceServicesService;
  let httpMock: HttpTestingController;
  const expectedUrl = `${environment.apiUrl}/duediligence/services`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        DueDiligenceServicesService,
      ],
    });

    service = TestBed.inject(DueDiligenceServicesService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('getAllServices should call the correct endpoint', () => {
    service.getAllServices().subscribe();

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('GET');
    req.flush([]);
  });

  it('createService should POST to the correct endpoint', () => {
    const submission: DueDiligenceServiceSubmission = {
      code: 'ENV',
      name: 'Environmental',
      description: 'Environmental due diligence',
      baseUrl: 'http://env',
      isActive: true,
      outputs: [],
      options: [],
    };

    service.createService(submission).subscribe();

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(submission);
    req.flush({
      id: 1,
      code: 'ENV',
      name: 'Environmental',
      description: 'Environmental due diligence',
      isActive: true,
      createdUtc: 1,
      createdBy: 'AHI\\test',
      modifiedUtc: 1,
      modifiedBy: 'AHI\\test',
      options: [],
      outputs: [],
      outputOptions: [],
    });
  });
});
