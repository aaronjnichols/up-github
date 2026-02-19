import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { provideHttpClient } from '@angular/common/http';
import { LoggingService } from 'app/services/logging/logging-service';
import { ClientLog } from 'app/services/logging/viewmodels';

describe('LoggingService', () => {
  let service: LoggingService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        LoggingService,
        provideZonelessChangeDetection(),
      ],
    });
    service = TestBed.inject(LoggingService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should send a log message to the server', () => {
    const log: ClientLog = { level: 'info', message: 'test' };

    service.log(log).subscribe();

    const req = httpMock.expectOne((request) => request.url.endsWith('/logs'));
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(log);
    req.flush({});
  });
});
