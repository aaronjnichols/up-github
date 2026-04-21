import { HttpErrorResponse } from '@angular/common/http';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { ToastService } from 'app/components/toast/toast.service';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  MailboxConnection,
  MailboxConnectionService,
  MailboxPreviewResponse,
  SharedMailboxSearchResult,
} from '../../services/mailbox-connection-service';
import { MailboxConnectionManager } from './mailbox-connection-manager';

describe('MailboxConnectionManager', () => {
  let fixture: ComponentFixture<MailboxConnectionManager>;
  let component: MailboxConnectionManager;

  const connection: MailboxConnection = {
    id: 1,
    projectId: 42,
    mailboxEmail: 'shared@atwell.com',
    mailboxDisplayName: 'TaskTracker Shared Mailbox',
    deleteProcessedEmails: true,
    onlyNewEmails: true,
    initialImportStartUtc: undefined,
    isEnabled: true,
    lastPollUtc: 1743026400000,
    connectedByDisplayName: 'Project Admin',
    createdUtc: 1743022800000,
  };

  const previewResponse: MailboxPreviewResponse = {
    sampleMode: 'importable',
    taskCount: 2,
    sampleEmails: [
      {
        messageId: 'message-1',
        subject: 'Sample email',
        fromEmail: 'shared@atwell.com',
        fromDisplayName: 'Shared Mailbox',
        receivedUtc: 1743022800000,
        classification: 'task',
      },
    ],
  };

  const mailboxServiceMock = {
    getConnection: vi.fn(() => of(null as MailboxConnection | null)),
    connectMailbox: vi.fn(() => of(connection)),
    previewMailbox: vi.fn(() => of(previewResponse)),
    updateMailbox: vi.fn(() => of(connection)),
    disconnectMailbox: vi.fn(() => of(void 0)),
    searchSharedMailboxes: vi.fn(() => of([] as SharedMailboxSearchResult[])),
  };

  const toastServiceMock = {
    success: vi.fn(),
    error: vi.fn(),
  };

  beforeEach(async () => {
    vi.restoreAllMocks();
    mailboxServiceMock.getConnection.mockClear();
    mailboxServiceMock.connectMailbox.mockClear();
    mailboxServiceMock.previewMailbox.mockClear();
    mailboxServiceMock.updateMailbox.mockClear();
    mailboxServiceMock.disconnectMailbox.mockClear();
    mailboxServiceMock.searchSharedMailboxes.mockClear();
    toastServiceMock.success.mockClear();
    toastServiceMock.error.mockClear();
    mailboxServiceMock.getConnection.mockReturnValue(of(null));

    await TestBed.configureTestingModule({
      imports: [MailboxConnectionManager],
      providers: [
        provideZonelessChangeDetection(),
        { provide: MailboxConnectionService, useValue: mailboxServiceMock },
        { provide: ToastService, useValue: toastServiceMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(MailboxConnectionManager);
    component = fixture.componentInstance;
    vi.spyOn(component, 'projectId').mockReturnValue(42);
    vi.spyOn(component, 'canManageMailbox').mockReturnValue(true);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load connection on init', () => {
    expect(mailboxServiceMock.getConnection).toHaveBeenCalledWith(42);
  });

  it('should display mailbox information when connected', async () => {
    mailboxServiceMock.getConnection.mockReturnValueOnce(of(connection));

    fixture = TestBed.createComponent(MailboxConnectionManager);
    component = fixture.componentInstance;
    vi.spyOn(component, 'projectId').mockReturnValue(42);
    vi.spyOn(component, 'canManageMailbox').mockReturnValue(true);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('TaskTracker Shared Mailbox');
    expect(text).toContain('Only new emails');
    expect(text).not.toContain('Test');
  });

  it('should default disconnected state to only new emails', () => {
    expect(fixture.nativeElement.querySelector('#mailbox-search')).toBeTruthy();
    expect(component['onlyNewEmails']()).toBe(true);

    const startDateInput = fixture.nativeElement.querySelector(
      '#mailbox-start-date',
    ) as HTMLInputElement;
    expect(startDateInput.disabled).toBe(true);
  });

  it('should clear start date when only new emails is enabled', () => {
    component['initialImportStartDate'].set('2026-03-01');

    component['toggleOnlyNewEmails'](true);

    expect(component['onlyNewEmails']()).toBe(true);
    expect(component['initialImportStartDate']()).toBe('');
  });

  it('should search shared mailboxes for the current project', () => {
    vi.useFakeTimers();

    try {
      mailboxServiceMock.searchSharedMailboxes.mockReturnValueOnce(of([]));

      (component['searchControl'] as FormControl<string>).setValue('shared');
      vi.advanceTimersByTime(300);

      expect(mailboxServiceMock.searchSharedMailboxes).toHaveBeenCalledWith(42, 'shared');
    } finally {
      vi.useRealTimers();
    }
  });

  it('should show an inline error message when no mailboxes match the search', () => {
    component['searchTerm'].set('portal');
    component['searchResults'].set([]);
    component['searching'].set(false);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('No matching mailboxes found');
    expect(text).not.toContain(
      'Search Microsoft Graph for a shared mailbox to connect to this project.',
    );
  });

  it('should preview mailbox emails for the selected mailbox', () => {
    component['selectedMailbox'].set({
      id: 'mailbox-id',
      displayName: 'Shared Mailbox',
      email: 'shared@atwell.com',
    });

    component['previewMailbox']();

    expect(mailboxServiceMock.previewMailbox).toHaveBeenCalledWith(42, {
      mailboxUserId: 'mailbox-id',
      mailboxEmail: 'shared@atwell.com',
      mailboxDisplayName: 'Shared Mailbox',
      onlyNewEmails: true,
      initialImportStartUtc: undefined,
    });
  });

  it('should render preview results', () => {
    component['preview'].set(previewResponse);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Test results');
    expect(text).toContain('2');
    expect(text).toContain('Sample email');
    expect(text).toContain('task');
  });

  it('should add a tooltip to reference-only preview labels', () => {
    component['preview'].set({
      sampleMode: 'referenceOnly',
      taskCount: 0,
      sampleEmails: [
        {
          messageId: 'message-reference',
          subject: 'Existing mailbox email',
          fromEmail: 'shared@atwell.com',
          fromDisplayName: 'Shared Mailbox',
          receivedUtc: 1743022800000,
          classification: 'reference-only',
        },
      ],
    });
    fixture.detectChanges();

    const badge = fixture.nativeElement.querySelector('.badge-ghost') as HTMLElement;

    expect(badge).toBeTruthy();
    expect(badge.getAttribute('title')).toBe(
      'This email is shown for verification only. When Only new emails is enabled, existing mailbox emails are not imported.',
    );
  });

  it('should show the preview error message returned by the api', () => {
    mailboxServiceMock.previewMailbox.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 400, error: 'Mailbox access denied.' })),
    );
    component['selectedMailbox'].set({
      id: 'mailbox-id',
      displayName: 'Shared Mailbox',
      email: 'shared@atwell.com',
    });

    component['previewMailbox']();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Mailbox access denied.');
    expect(toastServiceMock.error).toHaveBeenCalledWith(
      'Email Integration',
      'Mailbox access denied.',
    );
  });

  it('should include import settings when connecting a mailbox', () => {
    component['selectedMailbox'].set({
      id: 'mailbox-id',
      displayName: 'Shared Mailbox',
      email: 'shared@atwell.com',
    });
    component['deleteProcessedEmails'].set(true);
    component['toggleOnlyNewEmails'](false);
    component['initialImportStartDate'].set('2026-03-01');

    component['connectMailbox']();

    expect(mailboxServiceMock.connectMailbox).toHaveBeenCalledWith(42, {
      mailboxEmail: 'shared@atwell.com',
      mailboxDisplayName: 'Shared Mailbox',
      mailboxUserId: 'mailbox-id',
      deleteProcessedEmails: true,
      onlyNewEmails: false,
      initialImportStartUtc: new Date(2026, 2, 1).getTime(),
    });
  });

  it('should preview mailbox emails using the selected local start date', () => {
    component['selectedMailbox'].set({
      id: 'mailbox-id',
      displayName: 'Shared Mailbox',
      email: 'shared@atwell.com',
    });
    component['toggleOnlyNewEmails'](false);
    component['initialImportStartDate'].set('2026-04-02');

    component['previewMailbox']();

    expect(mailboxServiceMock.previewMailbox).toHaveBeenCalledWith(42, {
      mailboxUserId: 'mailbox-id',
      mailboxEmail: 'shared@atwell.com',
      mailboxDisplayName: 'Shared Mailbox',
      onlyNewEmails: false,
      initialImportStartUtc: new Date(2026, 3, 2).getTime(),
    });
  });

  it('should update mailbox email settings', () => {
    component['connection'].set(connection);
    component['deleteProcessedEmails'].set(false);

    component['updateMailbox']();

    expect(mailboxServiceMock.updateMailbox).toHaveBeenCalledWith(42, {
      deleteProcessedEmails: false,
    });
  });

  it('should call disconnect when the button is clicked', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    component['connection'].set(connection);
    component['disconnectMailbox']();

    expect(mailboxServiceMock.disconnectMailbox).toHaveBeenCalledWith(42);
  });
});
