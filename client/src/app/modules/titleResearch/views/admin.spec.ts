import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { BehaviorSubject, of } from 'rxjs';
import { vi } from 'vitest';
import { TitleResearchAdminRequestDetail } from '../components/title-research-admin-request-detail';
import { TitleResearchPromptEditorCard } from '../components/title-research-prompt-editor-card';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { TitleResearchAdmin } from './admin';

describe('TitleResearchAdmin', () => {
  let fixture: ComponentFixture<TitleResearchAdmin>;
  let component: TitleResearchAdmin;
  let router: Router;
  let routeUrl: BehaviorSubject<never[]>;
  let routeStub: {
    snapshot: {
      paramMap: ReturnType<typeof convertToParamMap>;
      routeConfig: { path: string };
    };
    url: ReturnType<BehaviorSubject<never[]>['asObservable']>;
  };
  let titleResearchRequestsService: {
    createPrompt: ReturnType<typeof vi.fn>;
    downloadFile: ReturnType<typeof vi.fn>;
    getAll: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    getLatestPrompts: ReturnType<typeof vi.fn>;
    retryFile: ReturnType<typeof vi.fn>;
    retry: ReturnType<typeof vi.fn>;
  };
  let toastService: {
    error: ReturnType<typeof vi.fn>;
    success: ReturnType<typeof vi.fn>;
    warning: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    routeUrl = new BehaviorSubject<never[]>([]);
    routeStub = {
      snapshot: {
        paramMap: convertToParamMap({}),
        routeConfig: { path: 'admin' },
      },
      url: routeUrl.asObservable(),
    };

    titleResearchRequestsService = {
      createPrompt: vi.fn().mockImplementation((request) =>
        of({
          id: 3,
          promptType: request.promptType,
          prompt: request.prompt,
          createdUtc: 30,
          createdBy: 'admin',
          modifiedUtc: 30,
          modifiedBy: 'admin',
        }),
      ),
      downloadFile: vi.fn().mockReturnValue(of(new Blob())),
      getAll: vi.fn().mockReturnValue(
        of([
          {
            id: 42,
            name: 'Request 42',
            status: 'PENDING',
            requestSetCount: 1,
            fileCount: 1,
            createdUtc: 1,
            createdBy: 'owner',
            modifiedUtc: 1,
            modifiedBy: 'owner',
          },
        ]),
      ),
      getById: vi.fn(),
      getLatestPrompts: vi.fn().mockReturnValue(
        of([
          {
            id: 1,
            promptType: 'SYSTEM',
            prompt: 'System prompt body',
            createdUtc: 10,
            createdBy: 'owner',
            modifiedUtc: 10,
            modifiedBy: 'owner',
          },
        ]),
      ),
      retryFile: vi.fn(),
      retry: vi.fn(),
    };

    toastService = {
      error: vi.fn(),
      success: vi.fn(),
      warning: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [TitleResearchAdmin],
      providers: [
        provideRouter([]),
        provideZonelessChangeDetection(),
        {
          provide: ActivatedRoute,
          useValue: routeStub,
        },
        {
          provide: CurrentUserService,
          useValue: {
            getUser: vi.fn().mockReturnValue(of({ claims: ['TITLERESEARCH_ADMIN'] })),
          },
        },
        {
          provide: TitleResearchRequestsService,
          useValue: titleResearchRequestsService,
        },
        {
          provide: ToastService,
          useValue: toastService,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchAdmin);
    component = fixture.componentInstance;
    router = TestBed.inject(Router);
    fixture.detectChanges();
  });

  it('should load requests and prompts for admins', () => {
    expect(titleResearchRequestsService.getAll).toHaveBeenCalled();
    expect(titleResearchRequestsService.getLatestPrompts).toHaveBeenCalled();
  });

  it('should render the extracted prompt-editor component on the prompts tab', () => {
    component['setActiveTab']('prompts');
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.directive(TitleResearchPromptEditorCard))).not.toBeNull();
  });

  it('should create a new prompt version when the prompt-editor component emits saveRequested', () => {
    component['setActiveTab']('prompts');
    component['updatePromptDraft']('SYSTEM', 'Updated system prompt');
    fixture.detectChanges();

    const promptCard = fixture.debugElement.query(By.directive(TitleResearchPromptEditorCard))
      .componentInstance as TitleResearchPromptEditorCard;
    promptCard.saveRequested.emit('SYSTEM');

    expect(titleResearchRequestsService.createPrompt).toHaveBeenCalledWith({
      promptType: 'SYSTEM',
      prompt: 'Updated system prompt',
    });
    expect(toastService.success).toHaveBeenCalledWith(
      'Prompt Updated',
      'SYSTEM prompt saved as a new version.',
    );
  });

  it('should navigate to a request-specific admin route when view details is clicked', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const summaryCard = fixture.debugElement.query(
      By.css('app-title-research-request-summary-card'),
    ).componentInstance as {
      requestOpened: { emit: (requestId: number) => void };
    };

    summaryCard.requestOpened.emit(42);

    expect(navigateSpy).toHaveBeenCalledWith(['/title-research/admin/requests', 42]);
  });

  it('should load the selected request when the request id is in the route', () => {
    titleResearchRequestsService.getById.mockReturnValue(
      of({
        id: 42,
        name: 'Request 42',
        status: 'PENDING',
        runbookUrl: null,
        createdBy: 'owner',
        createdUtc: 1,
        modifiedBy: 'owner',
        modifiedUtc: 1,
        requestSets: [],
      }),
    );
    routeStub.snapshot = {
      paramMap: convertToParamMap({ requestId: '42' }),
      routeConfig: { path: 'admin/requests/:requestId' },
    };

    routeUrl.next([]);
    fixture.detectChanges();

    expect(titleResearchRequestsService.getById).toHaveBeenCalledWith(42);
    expect(component['selectedRequest']()?.id).toBe(42);
  });

  it('should navigate back to the admin queue when the detail view requests it', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    component['selectedRequest'].set({
      id: 42,
      name: 'Request 42',
      status: 'FAILED',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [],
    });
    fixture.detectChanges();

    const detail = fixture.debugElement.query(By.directive(TitleResearchAdminRequestDetail))
      .componentInstance as TitleResearchAdminRequestDetail;
    detail.backRequested.emit();

    expect(navigateSpy).toHaveBeenCalledWith(['/title-research/admin']);
  });

  it('should retry failed requests when the admin detail component emits retryRequested', () => {
    titleResearchRequestsService.retry.mockReturnValue(
      of({
        id: 42,
        name: 'Request 42',
        status: 'PENDING',
        runbookUrl: null,
        createdBy: 'owner',
        createdUtc: 1,
        modifiedBy: 'admin',
        modifiedUtc: 2,
        requestSets: [
          {
            id: 10,
            name: 'Parcel A',
            status: 'PENDING',
            outputUrl: null,
            createdBy: 'owner',
            createdUtc: 1,
            modifiedBy: 'admin',
            modifiedUtc: 2,
            reviewStatus: 'PENDING',
            reviewedFileCount: 0,
            reviewableFileCount: 0,
            files: [],
          },
        ],
      }),
    );
    component['selectedRequest'].set({
      id: 42,
      name: 'Request 42',
      status: 'FAILED',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 10,
          name: 'Parcel A',
          status: 'FAILED',
          outputUrl: null,
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'PENDING',
          reviewedFileCount: 0,
          reviewableFileCount: 0,
          files: [],
        },
      ],
    });
    fixture.detectChanges();

    const detail = fixture.debugElement.query(By.directive(TitleResearchAdminRequestDetail))
      .componentInstance as TitleResearchAdminRequestDetail;
    detail.retryRequested.emit(42);

    expect(titleResearchRequestsService.retry).toHaveBeenCalledWith(42);
    expect(component['selectedRequest']()?.status).toBe('PENDING');
  });

  it('should retry failed files when the admin detail component emits fileRetryRequested', () => {
    titleResearchRequestsService.retryFile.mockReturnValue(
      of({
        id: 42,
        name: 'Request 42',
        status: 'PENDING',
        runbookUrl: null,
        createdBy: 'owner',
        createdUtc: 1,
        modifiedBy: 'admin',
        modifiedUtc: 2,
        requestSets: [
          {
            id: 10,
            name: 'Parcel A',
            status: 'PENDING',
            outputUrl: null,
            createdBy: 'owner',
            createdUtc: 1,
            modifiedBy: 'admin',
            modifiedUtc: 2,
            reviewStatus: 'PENDING',
            reviewedFileCount: 0,
            reviewableFileCount: 0,
            files: [
              {
                id: 20,
                requestSetId: 10,
                fileName: 'alpha.pdf',
                fileType: 'application/pdf',
                fileSize: 123,
                status: 'PENDING',
                createdBy: 'owner',
                createdUtc: 1,
                modifiedBy: 'admin',
                modifiedUtc: 2,
                downloadUrl: '/download',
                reviewStatus: 'PENDING',
                reviewedUtc: null,
                reviewedBy: null,
                log: null,
                hasCorrections: false,
                canReview: false,
              },
            ],
          },
        ],
      }),
    );
    component['selectedRequest'].set({
      id: 42,
      name: 'Request 42',
      status: 'FAILED',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 10,
          name: 'Parcel A',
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
              id: 20,
              requestSetId: 10,
              fileName: 'alpha.pdf',
              fileType: 'application/pdf',
              fileSize: 123,
              status: 'FAILED',
              createdBy: 'owner',
              createdUtc: 1,
              modifiedBy: 'owner',
              modifiedUtc: 1,
              downloadUrl: '/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              log: 'timed out',
              hasCorrections: false,
              canReview: false,
            },
          ],
        },
      ],
    });
    fixture.detectChanges();

    const detail = fixture.debugElement.query(By.directive(TitleResearchAdminRequestDetail))
      .componentInstance as TitleResearchAdminRequestDetail;
    detail.fileRetryRequested.emit({
      id: 20,
      requestSetId: 10,
      fileName: 'alpha.pdf',
      fileType: 'application/pdf',
      fileSize: 123,
      status: 'FAILED',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      downloadUrl: '/download',
      reviewStatus: 'PENDING',
      reviewedUtc: null,
      reviewedBy: null,
      log: 'timed out',
      hasCorrections: false,
      canReview: false,
    });

    expect(titleResearchRequestsService.retryFile).toHaveBeenCalledWith(42, 10, 20);
    expect(component['selectedRequest']()?.requestSets[0].files[0].status).toBe('PENDING');
    expect(toastService.success).toHaveBeenCalledWith(
      'Document Retried',
      'alpha.pdf was reset to pending.',
    );
  });
});
