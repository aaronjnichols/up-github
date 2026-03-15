import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TitleResearchAdminRequestDetail } from '../components/title-research-admin-request-detail';
import { TitleResearchPromptEditorCard } from '../components/title-research-prompt-editor-card';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { TitleResearchAdmin } from './admin';

describe('TitleResearchAdmin', () => {
  let fixture: ComponentFixture<TitleResearchAdmin>;
  let component: TitleResearchAdmin;
  let titleResearchRequestsService: {
    createPrompt: ReturnType<typeof vi.fn>;
    downloadFile: ReturnType<typeof vi.fn>;
    getAll: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    getLatestPrompts: ReturnType<typeof vi.fn>;
    retry: ReturnType<typeof vi.fn>;
  };
  let toastService: {
    error: ReturnType<typeof vi.fn>;
    success: ReturnType<typeof vi.fn>;
    warning: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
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
});
