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
    expect(fixture.nativeElement.textContent).not.toContain('PENDING');
  });

  it('should hide duplicate review badges when the status matches the review status', () => {
    component['activeTab'].set('detail');
    component['selectedRequest'].set({
      id: 43,
      name: 'Request 43',
      status: 'PENDING',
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
    const pendingTexts = Array.from(pendingBadges)
      .map((badge) => badge.textContent?.trim())
      .filter((text) => text === 'PENDING');

    expect(pendingTexts).toHaveLength(3);
  });
});
