import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from 'app/components/toast/toast.service';
import { environment } from 'environments/environment';
import { InAppNotificationService } from './inapp-notification.service';
import { InAppNotificationViewModel } from './inapp-notification.viewmodel';

describe('InAppNotificationService', () => {
  let service: InAppNotificationService;
  let httpMock: HttpTestingController;
  const toastService = {
    success: vi.fn(),
    error: vi.fn(),
    warning: vi.fn(),
    info: vi.fn(),
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [InAppNotificationService, { provide: ToastService, useValue: toastService }],
    });

    service = TestBed.inject(InAppNotificationService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    service.stopPolling();
    httpMock.verify();
    vi.clearAllMocks();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('startPolling should fetch notifications immediately', () => {
    service.startPolling();

    const req = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    expect(req.request.method).toBe('GET');
    req.flush([]);

    const unreadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    expect(unreadReq.request.method).toBe('GET');
    unreadReq.flush(0);
  });

  it('startPolling should not start twice', () => {
    service.startPolling();

    const req1 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req1.flush([]);
    const unreadReq1 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq1.flush(0);

    service.startPolling();

    httpMock.expectNone(`${environment.apiUrl}/notifications/inapp`);
    httpMock.expectNone(`${environment.apiUrl}/notifications/inapp/unread-count`);
  });

  it('syncNotifications should not fetch when not started', () => {
    service.syncNotifications();

    httpMock.expectNone(`${environment.apiUrl}/notifications/inapp`);
    httpMock.expectNone(`${environment.apiUrl}/notifications/inapp/unread-count`);
  });

  it('stopPolling should prevent additional sync requests', () => {
    service.startPolling();

    const req1 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req1.flush([]);
    const unreadReq1 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq1.flush(0);

    service.stopPolling();
    service.syncNotifications();

    httpMock.expectNone(`${environment.apiUrl}/notifications/inapp`);
    httpMock.expectNone(`${environment.apiUrl}/notifications/inapp/unread-count`);
  });

  it('displayAsToast should not display duplicate notifications', () => {
    const notification: InAppNotificationViewModel = {
      id: 1,
      title: 'Test',
      body: 'Body',
      toastType: 'info',
      createdUtc: Date.now(),
    };

    service.startPolling();

    const req1 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req1.flush([notification]);
    const unreadReq1 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq1.flush(1);

    expect(toastService.info).toHaveBeenCalledTimes(1);

    service.stopPolling();
    service.startPolling();

    const req2 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req2.flush([notification]);
    const unreadReq2 = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq2.flush(1);

    expect(toastService.info).toHaveBeenCalledTimes(1);
  });

  it('displayAsToast should call correct toast method for success type', () => {
    const notification: InAppNotificationViewModel = {
      id: 1,
      title: 'Success',
      body: 'Success body',
      toastType: 'success',
      createdUtc: Date.now(),
    };

    service.startPolling();

    const req = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req.flush([notification]);
    const unreadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq.flush(1);

    expect(toastService.success).toHaveBeenCalledWith(
      'Success',
      'Success body',
      expect.objectContaining({
        action: expect.objectContaining({
          label: 'Mark as Read',
        }),
      }),
    );

    const callArgs = toastService.success.mock.calls[0];
    callArgs![2].action.onClick();

    const markReadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/1/read`);
    markReadReq.flush({});
  });

  it('displayAsToast should call correct toast method for error type', () => {
    const notification: InAppNotificationViewModel = {
      id: 2,
      title: 'Error',
      body: 'Error body',
      toastType: 'error',
      createdUtc: Date.now(),
    };

    service.startPolling();

    const req = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req.flush([notification]);
    const unreadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq.flush(1);

    expect(toastService.error).toHaveBeenCalledWith(
      'Error',
      'Error body',
      expect.objectContaining({
        action: expect.objectContaining({
          label: 'Mark as Read',
        }),
      }),
    );
  });

  it('displayAsToast should call correct toast method for warning type', () => {
    const notification: InAppNotificationViewModel = {
      id: 3,
      title: 'Warning',
      body: 'Warning body',
      toastType: 'warning',
      createdUtc: Date.now(),
    };

    service.startPolling();

    const req = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req.flush([notification]);
    const unreadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq.flush(1);

    expect(toastService.warning).toHaveBeenCalledWith(
      'Warning',
      'Warning body',
      expect.objectContaining({
        action: expect.objectContaining({
          label: 'Mark as Read',
        }),
      }),
    );
  });

  it('displayAsToast should call correct toast method for info type', () => {
    const notification: InAppNotificationViewModel = {
      id: 4,
      title: 'Info',
      body: 'Info body',
      toastType: 'info',
      createdUtc: Date.now(),
    };

    service.startPolling();

    const req = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req.flush([notification]);
    const unreadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq.flush(1);

    expect(toastService.info).toHaveBeenCalledWith(
      'Info',
      'Info body',
      expect.objectContaining({
        action: expect.objectContaining({
          label: 'Mark as Read',
        }),
      }),
    );
  });

  it('should mark notification as read when action is clicked', () => {
    const notification: InAppNotificationViewModel = {
      id: 5,
      title: 'Test',
      body: 'Body',
      toastType: 'info',
      createdUtc: Date.now(),
    };

    service.startPolling();

    const req = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp`);
    req.flush([notification]);
    const unreadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/unread-count`);
    unreadReq.flush(1);

    const callArgs = toastService.info.mock.calls.find((c: unknown[]) => c[0] === 'Test') as [
      string,
      string,
      { action: { onClick: () => void } },
    ];
    expect(callArgs).toBeDefined();
    callArgs[2].action.onClick();

    const markReadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/5/read`);
    expect(markReadReq.request.method).toBe('PUT');
    markReadReq.flush({});
    expect(service.unreadCount()).toBe(0);
  });

  it('should decrement unread count when markAsRead succeeds', () => {
    service.unreadCount.set(2);

    service.markAsRead(9).subscribe();

    const markReadReq = httpMock.expectOne(`${environment.apiUrl}/notifications/inapp/9/read`);
    expect(markReadReq.request.method).toBe('PUT');
    markReadReq.flush({});

    expect(service.unreadCount()).toBe(1);
  });
});
