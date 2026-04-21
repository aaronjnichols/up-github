import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, NavigationEnd, Router } from '@angular/router';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { Subject } from 'rxjs';
import { RouteTelemetryService } from './route-telemetry-service';

describe('RouteTelemetryService', () => {
  let service: RouteTelemetryService;
  let routerEvents: Subject<unknown>;
  let routerMock: {
    events: ReturnType<Subject<unknown>['asObservable']>;
    routerState: {
      snapshot: {
        root: ActivatedRouteSnapshot;
      };
    };
  };
  let applicationInsightsServiceMock: {
    trackPageView: ReturnType<typeof vi.fn>;
  };
  let telemetryContextServiceMock: {
    setRouteContext: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    routerEvents = new Subject();
    routerMock = {
      events: routerEvents.asObservable(),
      routerState: {
        snapshot: {
          root: createSnapshot(),
        },
      },
    };
    applicationInsightsServiceMock = {
      trackPageView: vi.fn(),
    };
    telemetryContextServiceMock = {
      setRouteContext: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        RouteTelemetryService,
        provideZonelessChangeDetection(),
        { provide: Router, useValue: routerMock },
        { provide: ApplicationInsightsService, useValue: applicationInsightsServiceMock },
        { provide: TelemetryContextService, useValue: telemetryContextServiceMock },
      ],
    });

    service = TestBed.inject(RouteTelemetryService);
  });

  it('should normalize route segments from route config and track page view', () => {
    routerMock.routerState.snapshot.root = createSnapshot('task-tracker', createSnapshot(':id'));

    service.initialize();

    expect(telemetryContextServiceMock.setRouteContext).toHaveBeenCalledWith('/task-tracker/:id');
    expect(applicationInsightsServiceMock.trackPageView).toHaveBeenCalledWith('/task-tracker/:id');
  });

  it('should update telemetry on navigation end', () => {
    routerMock.routerState.snapshot.root = createSnapshot('whiteboard');
    service.initialize();
    vi.clearAllMocks();

    routerMock.routerState.snapshot.root = createSnapshot(
      'document-processor',
      createSnapshot('admin'),
    );
    routerEvents.next(
      new NavigationEnd(1, '/document-processor/admin', '/document-processor/admin'),
    );

    expect(telemetryContextServiceMock.setRouteContext).toHaveBeenCalledWith(
      '/document-processor/admin',
    );
    expect(applicationInsightsServiceMock.trackPageView).toHaveBeenCalledWith(
      '/document-processor/admin',
    );
  });

  it('should fall back to window.location.pathname when route config does not have paths', () => {
    routerMock.routerState.snapshot.root = createSnapshot();

    service.initialize();

    expect(telemetryContextServiceMock.setRouteContext).toHaveBeenCalledWith(
      window.location.pathname,
    );
    expect(applicationInsightsServiceMock.trackPageView).toHaveBeenCalledWith(
      window.location.pathname,
    );
  });
});

function createSnapshot(
  path?: string,
  firstChild: ActivatedRouteSnapshot | null = null,
): ActivatedRouteSnapshot {
  return {
    firstChild,
    routeConfig:
      path === undefined ? undefined : ({ path } as ActivatedRouteSnapshot['routeConfig']),
  } as ActivatedRouteSnapshot;
}
