import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  BrowserDynamicTestingModule,
  platformBrowserDynamicTesting,
} from '@angular/platform-browser-dynamic/testing';
import { environment } from './environment';
import { ObservatoryActivityLog } from './observatory-activity-log';
import { ObservatoryService } from './observatory-service';

try {
  TestBed.initTestEnvironment(BrowserDynamicTestingModule, platformBrowserDynamicTesting());
} catch {
}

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
    TestBed.resetTestingModule();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should request active logs by default', () => {
    throw new Error('not implemented');
  });

  it('should request historical logs when enabled', () => {
    throw new Error('not implemented');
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

    throw new Error('not implemented');
  });

  it('should bypass cache when force refresh is true', () => {
    throw new Error('not implemented');
  });
});
