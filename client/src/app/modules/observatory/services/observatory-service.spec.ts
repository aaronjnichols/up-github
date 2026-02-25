import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ObservatoryActivityLog } from 'app/modules/observatory/models/observatory-activity-log';
import { ObservatoryService } from 'app/modules/observatory/services/observatory-service';
import { environment } from 'environments/environment';

describe('ObservatoryService', () => {
  let service: ObservatoryService;
  let httpMock: HttpTestingController;
  let dateNowSpy: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    dateNowSpy = vi.spyOn(Date, 'now').mockReturnValue(1000);

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        ObservatoryService,
      ],
    });

    service = TestBed.inject(ObservatoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    dateNowSpy.mockRestore();
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should request active logs by default', () => {
    service.getLogs().subscribe();

    const request = httpMock.expectOne(`${environment.apiUrl}/observatory/logs?historical=false`);
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('should request historical logs when enabled', () => {
    service.getLogs(true).subscribe();

    const request = httpMock.expectOne(`${environment.apiUrl}/observatory/logs?historical=true`);
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('should return cached active logs within five minutes', () => {
    const logs: ObservatoryActivityLog[] = [
      {
        id: 'a1',
        username: 'AHI\\test.user',
        moduleCode: 'PTO',
        route: '/pto/requests',
        started: 1000,
        lastSeen: 1200,
        ended: null,
        endReason: null,
        interactionCount: 2,
      },
    ];

    service.getLogs(false).subscribe();
    const request = httpMock.expectOne(`${environment.apiUrl}/observatory/logs?historical=false`);
    request.flush(logs);

    dateNowSpy.mockReturnValue(1000 + 60_000);
    let cachedLogs: ObservatoryActivityLog[] = [];
    service.getLogs(false).subscribe((response) => {
      cachedLogs = response;
    });

    httpMock.expectNone(`${environment.apiUrl}/observatory/logs?historical=false`);
    expect(cachedLogs).toEqual(logs);
  });

  it('should bypass cache when force refresh is true', () => {
    service.getLogs(false).subscribe();
    const firstRequest = httpMock.expectOne(
      `${environment.apiUrl}/observatory/logs?historical=false`,
    );
    firstRequest.flush([]);

    dateNowSpy.mockReturnValue(1000 + 60_000);
    service.getLogs(false, true).subscribe();

    const secondRequest = httpMock.expectOne(
      `${environment.apiUrl}/observatory/logs?historical=false`,
    );
    secondRequest.flush([]);
  });
});
