import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ToastService } from 'app/components/toast/toast.service';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { UserNavViewModel } from 'app/services/current-user/viewmodels/user-nav-viewmodel';
import { UserViewModel } from 'app/services/current-user/viewmodels/user-viewmodel';
import { environment } from 'environments/environment';
import { vi } from 'vitest';

describe('CurrentUserService', () => {
  let applicationInsightsServiceSpy: {
    trackOperationResult: ReturnType<typeof vi.fn>;
  };
  let service: CurrentUserService;
  let httpTestingController: HttpTestingController;
  let toastServiceSpy: {
    error: ReturnType<typeof vi.fn>;
    warning: ReturnType<typeof vi.fn>;
  };
  const userUrl = `${environment.apiUrl}/users/current`;
  const userNavUrl = `${environment.apiUrl}/users/current/nav`;

  const user: UserViewModel = {
    id: 'test-id',
    name: 'AHI\\test.user',
    claims: ['PTO_ADMIN'],
  };

  const navItems: NavigationRouteViewModel[] = [
    {
      id: 1,
      name: 'PTO',
      description: 'PTO route',
      routeCode: 'pto',
      iconCode: 'calendar_today',
      externalURI: '',
      securityGroups: 'AHI\\PTO Admins',
      openInNewTab: false,
      isEnabled: true,
      isBeta: false,
      requiredBrowser: null,
    },
  ];

  const userNav: UserNavViewModel = {
    navItems,
  };

  beforeEach(() => {
    applicationInsightsServiceSpy = {
      trackOperationResult: vi.fn(),
    };
    toastServiceSpy = {
      error: vi.fn(),
      warning: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        {
          provide: ApplicationInsightsService,
          useValue: applicationInsightsServiceSpy as unknown as ApplicationInsightsService,
        },
        { provide: ToastService, useValue: toastServiceSpy as unknown as ToastService },
      ],
    });
    service = TestBed.inject(CurrentUserService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should cache successful getUser responses', () => {
    let firstResponse: UserViewModel | undefined;
    let secondResponse: UserViewModel | undefined;

    service.getUser().subscribe((result) => (firstResponse = result));
    service.getUser().subscribe((result) => (secondResponse = result));

    const request = httpTestingController.expectOne(userUrl);
    expect(request.request.method).toBe('GET');
    request.flush(user);

    expect(firstResponse).toEqual(user);
    expect(secondResponse).toEqual(user);
  });

  it('should retry once when getUser fails on the first attempt', () => {
    let response: UserViewModel | undefined;

    service.getUser().subscribe((result) => (response = result));

    const firstRequest = httpTestingController.expectOne(userUrl);
    firstRequest.flush('Auth failed', { status: 401, statusText: 'Unauthorized' });

    const secondRequest = httpTestingController.expectOne(userUrl);
    secondRequest.flush(user);

    expect(response).toEqual(user);
    expect(applicationInsightsServiceSpy.trackOperationResult).toHaveBeenCalledWith(
      expect.objectContaining({
        operationName: 'CurrentUser.Load',
        retryCount: 1,
        success: true,
      }),
    );
    expect(toastServiceSpy.error).not.toHaveBeenCalled();
    expect(toastServiceSpy.warning).not.toHaveBeenCalled();
  });

  it('should clear cached user when getUser fails after retry exhaustion', () => {
    let firstError: unknown;
    let secondResponse: UserViewModel | undefined;

    service.getUser().subscribe({
      next: () => undefined,
      error: (error: unknown) => {
        firstError = error;
      },
    });

    const firstRequest = httpTestingController.expectOne(userUrl);
    firstRequest.flush('Auth failed', { status: 401, statusText: 'Unauthorized' });

    const secondRequest = httpTestingController.expectOne(userUrl);
    secondRequest.flush('Auth failed', { status: 401, statusText: 'Unauthorized' });

    const thirdRequest = httpTestingController.expectOne(userUrl);
    thirdRequest.flush('Auth failed', { status: 401, statusText: 'Unauthorized' });

    expect(firstError).toBeTruthy();
    expect(applicationInsightsServiceSpy.trackOperationResult).toHaveBeenCalledWith(
      expect.objectContaining({
        errorCode: 'HTTP_401',
        operationName: 'CurrentUser.Load',
        retryCount: 2,
        success: false,
      }),
    );
    expect(toastServiceSpy.error).toHaveBeenCalledWith(
      'Authentication Failed',
      'Please refresh the page and try again.',
    );

    service.getUser().subscribe((result) => (secondResponse = result));

    const fourthRequest = httpTestingController.expectOne(userUrl);
    fourthRequest.flush(user);

    expect(secondResponse).toEqual(user);
  });

  it('should show identity warning when user id is unresolved', () => {
    const unresolvedUser: UserViewModel = {
      id: '',
      name: 'AHI\\test.user',
      claims: ['PTO_ADMIN'],
    };
    let response: UserViewModel | undefined;

    service.getUser().subscribe((result) => (response = result));

    const request = httpTestingController.expectOne(userUrl);
    request.flush(unresolvedUser);

    expect(response).toEqual(unresolvedUser);
    expect(toastServiceSpy.warning).toHaveBeenCalledWith(
      'Microsoft Identity Issue',
      'We could not fully resolve your Microsoft Graph Identity. Please try refreshing and contact support if this issue persists.',
    );
  });

  it('should request user first before requesting user navigation', () => {
    let response: UserNavViewModel | undefined;

    service.getUserNav().subscribe((result) => (response = result));

    const userRequest = httpTestingController.expectOne(userUrl);
    userRequest.flush(user);

    const navRequest = httpTestingController.expectOne(userNavUrl);
    navRequest.flush(userNav);

    expect(response).toEqual(userNav);
  });

  it('should not request user navigation when user auth fails', () => {
    let requestError: unknown;

    service.getUserNav().subscribe({
      next: () => undefined,
      error: (error: unknown) => {
        requestError = error;
      },
    });

    const firstRequest = httpTestingController.expectOne(userUrl);
    firstRequest.flush('Auth failed', { status: 401, statusText: 'Unauthorized' });

    const secondRequest = httpTestingController.expectOne(userUrl);
    secondRequest.flush('Auth failed', { status: 401, statusText: 'Unauthorized' });

    const thirdRequest = httpTestingController.expectOne(userUrl);
    thirdRequest.flush('Auth failed', { status: 401, statusText: 'Unauthorized' });

    httpTestingController.expectNone(userNavUrl);
    expect(requestError).toBeTruthy();
    expect(toastServiceSpy.error).toHaveBeenCalledWith(
      'Authentication Failed',
      'Please refresh the page and try again.',
    );
  });
});
