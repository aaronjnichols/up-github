import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';
import { vi } from 'vitest';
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
      downloadFile: vi.fn(),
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
          {
            id: 2,
            promptType: 'USER',
            prompt: 'User prompt body',
            createdUtc: 20,
            createdBy: 'owner',
            modifiedUtc: 20,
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
    expect(fixture.nativeElement.textContent).toContain('Requests');
    expect(fixture.nativeElement.textContent).toContain('Prompts');
  });

  it('should show prompt editors on the prompts tab', () => {
    component['setActiveTab']('prompts');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('SYSTEM');
    expect(fixture.nativeElement.textContent).toContain('USER');
    expect(component['promptEditors']().find((item) => item.promptType === 'SYSTEM')?.prompt).toBe(
      'System prompt body',
    );
    expect(component['promptEditors']().find((item) => item.promptType === 'USER')?.prompt).toBe(
      'User prompt body',
    );
  });

  it('should create a new prompt version when updating a prompt', () => {
    component['setActiveTab']('prompts');
    component['updatePromptDraft']('SYSTEM', 'Updated system prompt');
    fixture.detectChanges();

    component['savePrompt']('SYSTEM');
    fixture.detectChanges();

    expect(titleResearchRequestsService.createPrompt).toHaveBeenCalledWith({
      promptType: 'SYSTEM',
      prompt: 'Updated system prompt',
    });
    expect(component['promptEditors']().find((item) => item.promptType === 'SYSTEM')?.id).toBe(3);
    expect(component['promptEditors']().find((item) => item.promptType === 'SYSTEM')?.prompt).toBe(
      'Updated system prompt',
    );
    expect(toastService.success).toHaveBeenCalledWith(
      'Prompt Updated',
      'SYSTEM prompt saved as a new version.',
    );
  });

  it('should show the file log for failed files in the requests tab', () => {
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
              downloadUrl: '/titleresearch/requests/42/files/20/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              log: 'OpenAI request timed out after 300 seconds.',
              hasCorrections: false,
              canReview: false,
            },
          ],
        },
      ],
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Log');
    expect(fixture.nativeElement.textContent).toContain(
      'OpenAI request timed out after 300 seconds.',
    );
  });

  it('should retry failed requests and update the detail state', () => {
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
                downloadUrl: '/titleresearch/requests/42/files/20/download',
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
              downloadUrl: '/titleresearch/requests/42/files/20/download',
              reviewStatus: 'PENDING',
              reviewedUtc: null,
              reviewedBy: null,
              log: 'failed',
              hasCorrections: false,
              canReview: false,
            },
          ],
        },
      ],
    });

    component['retryRequest'](42);

    expect(titleResearchRequestsService.retry).toHaveBeenCalledWith(42);
    expect(component['selectedRequest']()?.status).toBe('PENDING');
    expect(component['selectedRequest']()?.requestSets[0].files[0].status).toBe('PENDING');
    expect(toastService.success).toHaveBeenCalledWith(
      'Request Retried',
      'Request 42 was reset to pending.',
    );
  });
});
