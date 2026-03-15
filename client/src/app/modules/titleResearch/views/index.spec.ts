import { HttpResponse } from '@angular/common/http';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TitleResearchRequestRunbookCard } from '../components/title-research-request-runbook-card';
import { TitleResearchRequestSetCard } from '../components/title-research-request-set-card';
import { TitleResearchRequestSetDraftList } from '../components/title-research-request-set-draft-list';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { TitleResearchIndex } from './index';

describe('TitleResearchIndex', () => {
  let fixture: ComponentFixture<TitleResearchIndex>;
  let component: TitleResearchIndex;
  let router: Router;
  let titleResearchRequestsService: {
    create: ReturnType<typeof vi.fn>;
    downloadRequestRunbook: ReturnType<typeof vi.fn>;
    downloadSetRunbook: ReturnType<typeof vi.fn>;
    downloadFile: ReturnType<typeof vi.fn>;
    getAll: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    titleResearchRequestsService = {
      create: vi.fn(),
      downloadRequestRunbook: vi
        .fn()
        .mockReturnValue(of(new HttpResponse<Blob>({ body: new Blob() }))),
      downloadSetRunbook: vi
        .fn()
        .mockReturnValue(of(new HttpResponse<Blob>({ body: new Blob() }))),
      downloadFile: vi.fn().mockReturnValue(of(new HttpResponse<Blob>({ body: new Blob() }))),
      getAll: vi.fn().mockReturnValue(of([])),
      getById: vi.fn(),
    };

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
          useValue: titleResearchRequestsService,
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
    router = TestBed.inject(Router);
    fixture.detectChanges();
  });

  it('should render the extracted draft-list component on the new tab', () => {
    expect(fixture.debugElement.query(By.directive(TitleResearchRequestSetDraftList))).not.toBeNull();
  });

  it('should wire request-set review and runbook events in the detail view', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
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
          outputUrl: '/titleresearch/requests/42/sets/10/runbook',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'PENDING',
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
              downloadUrl: '/download',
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

    const setCard = fixture.debugElement.query(By.directive(TitleResearchRequestSetCard))
      .componentInstance as TitleResearchRequestSetCard;
    const runbookCard = fixture.debugElement.query(By.directive(TitleResearchRequestRunbookCard))
      .componentInstance as TitleResearchRequestRunbookCard;

    setCard.reviewRequested.emit(20);
    setCard.setRunbookRequested.emit(component['selectedRequest']()!.requestSets[0]);
    runbookCard.runbookRequested.emit();

    expect(navigateSpy).toHaveBeenCalledWith([
      '/title-research/requests',
      42,
      'review',
      10,
      'files',
      20,
    ]);
    expect(titleResearchRequestsService.downloadSetRunbook).toHaveBeenCalledWith(42, 10);
    expect(titleResearchRequestsService.downloadRequestRunbook).toHaveBeenCalledWith(42);
  });
});
