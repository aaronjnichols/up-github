import { HttpResponse } from '@angular/common/http';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { TitleResearchIndex } from './index';

describe('TitleResearchIndex', () => {
  let fixture: ComponentFixture<TitleResearchIndex>;
  let component: TitleResearchIndex;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchIndex],
      providers: [
        provideRouter([]),
        provideZonelessChangeDetection(),
        {
          provide: CurrentUserService,
          useValue: {
            getUser: vi.fn().mockReturnValue(of({ claims: [] })),
          },
        },
        {
          provide: TitleResearchRequestsService,
          useValue: {
            create: vi.fn(),
            downloadRequestRunbook: vi
              .fn()
              .mockReturnValue(of(new HttpResponse<Blob>({ body: new Blob() }))),
            downloadSetRunbook: vi
              .fn()
              .mockReturnValue(of(new HttpResponse<Blob>({ body: new Blob() }))),
            downloadFile: vi.fn(),
            getAll: vi.fn().mockReturnValue(of([])),
            getById: vi.fn(),
          },
        },
        {
          provide: ToastService,
          useValue: {
            error: vi.fn(),
            success: vi.fn(),
            warning: vi.fn(),
          },
        },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({}),
              routeConfig: { path: 'new' },
            },
            url: of([]),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchIndex);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should show review entry points for reviewable files in the detail view', () => {
    component['activeTab'].set('detail');
    component['selectedRequest'].set({
      id: 42,
      name: 'Request 42',
      status: 'COMPLETED',
      runbookUrl: '/titleresearch/requests/42/runbook',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 10,
          name: 'Parcel A',
          status: 'COMPLETED',
          outputUrl: null,
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'IN_PROGRESS',
          reviewedFileCount: 0,
          reviewableFileCount: 1,
          files: [
            {
              id: 20,
              requestSetId: 10,
              fileName: 'alpha.pdf',
              fileType: 'application/pdf',
              fileSize: 123,
              status: 'COMPLETED',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/titleresearch/requests/42/files/20/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              hasCorrections: false,
              canReview: true,
            },
          ],
        },
      ],
    });

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Review Set');
    expect(fixture.nativeElement.textContent).toContain('Review File');
    expect(fixture.nativeElement.textContent).toContain('Download Full Runbook');
    expect(fixture.nativeElement.textContent).not.toContain('PENDING');
    expect(fixture.nativeElement.textContent).toContain('Pending Review');
    expect(fixture.nativeElement.textContent).not.toContain('COMPLETED');
    expect(fixture.nativeElement.textContent).not.toContain('Processing');
  });

  it('should hide duplicate review badges when the status matches the review status', () => {
    component['activeTab'].set('detail');
    component['selectedRequest'].set({
      id: 43,
      name: 'Request 43',
      status: 'PENDING',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 11,
          name: 'Parcel B',
          status: 'PENDING',
          outputUrl: null,
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'PENDING',
          reviewedFileCount: 0,
          reviewableFileCount: 1,
          files: [
            {
              id: 21,
              requestSetId: 11,
              fileName: 'beta.pdf',
              fileType: 'application/pdf',
              fileSize: 456,
              status: 'PENDING',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/titleresearch/requests/43/files/21/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              hasCorrections: false,
              canReview: true,
            },
          ],
        },
      ],
    });

    fixture.detectChanges();

    const pendingBadges = fixture.nativeElement.querySelectorAll(
      '.badge',
    ) as NodeListOf<HTMLElement>;
    const badgeTexts = Array.from(pendingBadges)
      .map((badge) => badge.textContent?.trim())
      .filter((text): text is string => Boolean(text));

    expect(badgeTexts).toContain('PENDING');
    expect(fixture.nativeElement.textContent).not.toContain('Processing');
    expect(fixture.nativeElement.textContent).toContain('PENDING');
    expect(badgeTexts.filter((text) => text === 'PENDING')).toHaveLength(3);
  });

  it('should show a compact reviewed indicator instead of reviewed text', () => {
    component['activeTab'].set('detail');
    component['selectedRequest'].set({
      id: 46,
      name: 'Request 46',
      status: 'COMPLETED',
      runbookUrl: '/titleresearch/requests/46/runbook',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 14,
          name: 'Parcel E',
          status: 'COMPLETED',
          outputUrl: null,
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'REVIEWED',
          reviewedFileCount: 1,
          reviewableFileCount: 1,
          files: [
            {
              id: 25,
              requestSetId: 14,
              fileName: 'reviewed.pdf',
              fileType: 'application/pdf',
              fileSize: 100,
              status: 'COMPLETED',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/titleresearch/requests/46/files/25/download',
              reviewStatus: 'REVIEWED',
              reviewedUtc: 2,
              reviewedBy: 'owner',
              hasCorrections: false,
              canReview: true,
            },
          ],
        },
      ],
    });

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Pending Review');
    expect(fixture.nativeElement.textContent).not.toContain('REVIEWED');
    expect(fixture.nativeElement.querySelectorAll('[title="Reviewed"]').length).toBe(2);
  });

  it('should render a set runbook download button without exposing a raw anchor url', () => {
    component['activeTab'].set('detail');
    component['selectedRequest'].set({
      id: 47,
      name: 'Request 47',
      status: 'COMPLETED',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 15,
          name: 'Parcel F',
          status: 'COMPLETED',
          outputUrl: '/titleresearch/requests/47/sets/15/runbook',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'REVIEWED',
          reviewedFileCount: 1,
          reviewableFileCount: 1,
          files: [
            {
              id: 26,
              requestSetId: 15,
              fileName: 'reviewed.pdf',
              fileType: 'application/pdf',
              fileSize: 100,
              status: 'COMPLETED',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/titleresearch/requests/47/files/26/download',
              reviewStatus: 'REVIEWED',
              reviewedUtc: 2,
              reviewedBy: 'owner',
              hasCorrections: false,
              canReview: true,
            },
          ],
        },
      ],
    });

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Download Runbook');
    expect(
      fixture.nativeElement.querySelector(
        'a[href="/titleresearch/requests/47/sets/15/runbook"]',
      ),
    ).toBeNull();
  });

  it('should only show processing labels for incomplete statuses in the detail view', () => {
    component['activeTab'].set('detail');
    component['selectedRequest'].set({
      id: 45,
      name: 'Request 45',
      status: 'IN_PROGRESS',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 13,
          name: 'Parcel D',
          status: 'COMPLETED',
          outputUrl: null,
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'PENDING',
          reviewedFileCount: 0,
          reviewableFileCount: 1,
          files: [
            {
              id: 23,
              requestSetId: 13,
              fileName: 'done.pdf',
              fileType: 'application/pdf',
              fileSize: 100,
              status: 'COMPLETED',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/titleresearch/requests/45/files/23/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              hasCorrections: false,
              canReview: true,
            },
            {
              id: 24,
              requestSetId: 13,
              fileName: 'working.pdf',
              fileType: 'application/pdf',
              fileSize: 100,
              status: 'PROCESSING',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/titleresearch/requests/45/files/24/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              hasCorrections: false,
              canReview: true,
            },
          ],
        },
      ],
    });

    fixture.detectChanges();

    const processingLabels = fixture.nativeElement.textContent.match(/Processing/g) ?? [];

    expect(processingLabels).toHaveLength(0);
  });

  it('should show the file log for failed files in the detail view', () => {
    component['activeTab'].set('detail');
    component['selectedRequest'].set({
      id: 44,
      name: 'Request 44',
      status: 'FAILED',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 12,
          name: 'Parcel C',
          status: 'FAILED',
          outputUrl: null,
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'PENDING',
          reviewedFileCount: 0,
          reviewableFileCount: 0,
          files: [
            {
              id: 22,
              requestSetId: 12,
              fileName: 'gamma.pdf',
              fileType: 'application/pdf',
              fileSize: 789,
              status: 'FAILED',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/titleresearch/requests/44/files/22/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              log: 'The worker could not parse page 2.',
              hasCorrections: false,
              canReview: false,
            },
          ],
        },
      ],
    });

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Log');
    expect(fixture.nativeElement.textContent).toContain('The worker could not parse page 2.');
  });
});
