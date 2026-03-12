import { HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { TextArea } from 'app/components/textarea/textarea';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TitleResearchNavBar } from '../components/title-research-nav-bar';
import { TitleResearchRequestSummaryCard } from '../components/title-research-request-summary-card';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { saveFile } from '../utils/save-file';
import { TitleResearchPromptViewModel } from '../viewmodels/title-research-prompt';
import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSummaryViewModel,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';

type AdminTab = 'requests' | 'prompts';

type TitleResearchPromptEditor = TitleResearchPromptViewModel & {
  draftPrompt: string;
};

@Component({
  selector: 'app-title-research-admin',
  imports: [
    Button,
    Card,
    FormsModule,
    Icon,
    PageComponent,
    TextArea,
    TitleResearchNavBar,
    TitleResearchRequestSummaryCard,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-title-research-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>

      <div class="mx-auto flex w-full max-w-6xl flex-col gap-6 p-6">
        <div class="space-y-2">
          <div class="text-lg font-semibold">Title Research Admin</div>
          <div class="text-sm opacity-70">
            Review submitted requests and manage the versioned prompts used by the worker.
          </div>
        </div>

        @if (!isAdmin()) {
          <app-card classes="bg-base-100" [hoverable]="false">
            <div class="flex items-center gap-2 text-error">
              <app-icon iconCode="error" />
              <span>Admin access is required for this page.</span>
            </div>
          </app-card>
        } @else {
          <div role="tablist" class="tabs-box tabs bg-base-200 p-1 tabs-sm">
            <button
              type="button"
              role="tab"
              class="tab text-xs font-bold uppercase transition-all"
              [class.tab-active]="activeTab() === 'requests'"
              (click)="setActiveTab('requests')">
              Requests
            </button>
            <button
              type="button"
              role="tab"
              class="tab text-xs font-bold uppercase transition-all"
              [class.tab-active]="activeTab() === 'prompts'"
              (click)="setActiveTab('prompts')">
              Prompts
            </button>
          </div>

          @if (activeTab() === 'requests') {
            @if (!selectedRequest()) {
              <div class="flex items-center justify-end">
                <app-button
                  text="Refresh"
                  icon="refresh"
                  color="Ghost"
                  [loading]="isLoadingRequests()"
                  [disabled]="isLoadingRequests()"
                  (click)="loadRequests()" />
              </div>

              @if (isLoadingRequests()) {
                <div class="flex justify-center p-10">
                  <span class="loading loading-lg loading-spinner"></span>
                </div>
              } @else if (requestSummaries().length === 0) {
                <app-card classes="bg-base-100" [hoverable]="false">
                  <div class="text-sm opacity-70">No requests found.</div>
                </app-card>
              } @else {
                <div class="grid grid-cols-1 gap-4">
                  @for (request of requestSummaries(); track request.id) {
                    <app-title-research-request-summary-card
                      [request]="request"
                      [isLoading]="loadingRequestId() === request.id"
                      [isDisabled]="loadingRequestId() !== null"
                      (requestOpened)="openRequest($event)" />
                  }
                </div>
              }
            } @else if (selectedRequest(); as request) {
              <div class="flex items-center justify-between gap-3">
                <app-button
                  text="Back to Queue"
                  icon="arrow_back"
                  color="Ghost"
                  (click)="selectedRequest.set(null)" />
                <div class="flex items-center gap-2">
                  @if (canRetryRequest(request)) {
                    <app-button
                      text="Retry"
                      icon="refresh"
                      color="Warning"
                      classes="btn-soft"
                      [loading]="retryingRequestId() === request.id"
                      [disabled]="loadingRequestId() !== null || retryingRequestId() !== null"
                      (click)="retryRequest(request.id)" />
                  }
                  <app-button
                    text="Refresh Detail"
                    icon="refresh"
                    color="Ghost"
                    [loading]="loadingRequestId() === request.id"
                    [disabled]="loadingRequestId() !== null || retryingRequestId() !== null"
                    (click)="openRequest(request.id)" />
                </div>
              </div>

              <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
                <div class="flex flex-col gap-2">
                  <div class="text-lg font-semibold">{{ request.name }}</div>
                  <div class="text-sm opacity-70">
                    {{ request.status }} • {{ request.requestSets.length }} set(s)
                  </div>
                  <div class="text-xs opacity-60">
                    Created {{ formatTimestamp(request.createdUtc) }} by {{ request.createdBy }}
                  </div>
                </div>
              </app-card>

              <div class="grid grid-cols-1 gap-4">
                @for (
                  requestSet of request.requestSets;
                  track requestSet.id;
                  let setIndex = $index
                ) {
                  <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
                    <div class="flex flex-col gap-3">
                      <div class="text-base font-semibold">
                        Set {{ setIndex + 1 }}: {{ requestSet.name }}
                      </div>
                      <div class="text-sm opacity-70">
                        {{ requestSet.status }} • {{ requestSet.files.length }} file(s)
                      </div>

                      <div class="flex flex-col gap-2">
                        @for (file of requestSet.files; track file.id) {
                          <div
                            class="flex items-center justify-between gap-3 rounded border border-base-300 p-3">
                            <div class="min-w-0">
                              <a
                                class="link truncate text-sm font-medium link-primary link-hover"
                                href=""
                                [class.pointer-events-none]="isFileDownloading(file.id)"
                                [class.opacity-60]="isFileDownloading(file.id)"
                                (click)="$event.preventDefault(); download(request.id, file)">
                                {{ file.fileName }}
                              </a>
                              <div class="text-xs opacity-70">
                                Processing: {{ file.status }} • {{ file.fileType }} •
                                {{ formatFileSize(file.fileSize) }}
                              </div>
                              @if (file.status.trim().toUpperCase() === 'FAILED' && file.log) {
                                <div class="mt-2 grid gap-1 text-xs">
                                  <div
                                    class="font-semibold tracking-[0.16em] text-base-content/60 uppercase">
                                    Log
                                  </div>
                                  <div
                                    class="rounded border border-error/30 bg-error/10 px-2 py-1 whitespace-pre-wrap text-base-content/80">
                                    {{ file.log }}
                                  </div>
                                </div>
                              }
                            </div>
                          </div>
                        }
                      </div>
                    </div>
                  </app-card>
                }
              </div>
            }
          }

          @if (activeTab() === 'prompts') {
            <div class="flex items-center justify-end">
              <app-button
                text="Refresh"
                icon="refresh"
                color="Ghost"
                [loading]="isLoadingPrompts()"
                [disabled]="isLoadingPrompts()"
                (click)="loadPrompts()" />
            </div>

            @if (isLoadingPrompts()) {
              <div class="flex justify-center p-10">
                <span class="loading loading-lg loading-spinner"></span>
              </div>
            } @else if (promptEditors().length === 0) {
              <app-card classes="bg-base-100" [hoverable]="false">
                <div class="text-sm opacity-70">No prompts found.</div>
              </app-card>
            } @else {
              <div class="grid grid-cols-1 gap-4">
                @for (prompt of promptEditors(); track prompt.promptType) {
                  <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
                    <div class="flex flex-col gap-4">
                      <div
                        class="flex flex-col gap-2 md:flex-row md:items-start md:justify-between">
                        <div class="space-y-1">
                          <div class="text-base font-semibold">{{ prompt.promptType }}</div>
                          @if (
                            prompt.id !== null && prompt.modifiedUtc !== null && prompt.modifiedBy
                          ) {
                            <div class="text-xs opacity-60">
                              Latest saved {{ formatTimestamp(prompt.modifiedUtc) }} by
                              {{ prompt.modifiedBy }}
                            </div>
                          } @else {
                            <div class="text-xs opacity-60">No saved prompt yet for this type.</div>
                          }
                        </div>
                        <app-button
                          text="Update Prompt"
                          icon="save"
                          color="Primary"
                          classes="btn-soft"
                          size="Small"
                          [loading]="isSavingPrompt(prompt.promptType)"
                          [disabled]="!canSavePrompt(prompt)"
                          (click)="savePrompt(prompt.promptType)" />
                      </div>

                      <app-textarea
                        label="Prompt"
                        [rows]="10"
                        [ngModel]="prompt.draftPrompt"
                        [disabled]="isSavingPrompt(prompt.promptType)"
                        (ngModelChange)="updatePromptDraft(prompt.promptType, $event)" />
                    </div>
                  </app-card>
                }
              </div>
            }
          }
        }

        @if (errorMessage()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ errorMessage() }}</span>
          </div>
        }
      </div>
    </app-page>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchAdmin implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly titleResearchRequestsService = inject(TitleResearchRequestsService);
  private readonly toastService = inject(ToastService);

  protected readonly isAdmin = signal(false);
  protected readonly activeTab = signal<AdminTab>('requests');
  protected readonly isLoadingRequests = signal(false);
  protected readonly isLoadingPrompts = signal(false);
  protected readonly loadingRequestId = signal<number | null>(null);
  protected readonly retryingRequestId = signal<number | null>(null);
  protected readonly errorMessage = signal('');
  protected readonly selectedRequest = signal<TitleResearchRequestViewModel | null>(null);
  protected readonly requestSummaries = signal<TitleResearchRequestSummaryViewModel[]>([]);
  protected readonly promptEditors = signal<TitleResearchPromptEditor[]>([]);
  protected readonly savingPromptTypes = signal<Set<string>>(new Set<string>());
  protected readonly downloadingFileIds = signal<Set<number>>(new Set<number>());

  ngOnInit() {
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        const admin = user.claims.includes('TITLERESEARCH_ADMIN');
        this.isAdmin.set(admin);
        if (admin) {
          this.loadRequests();
          this.loadPrompts();
        }
      },
      error: () => {
        this.errorMessage.set('Unable to load current user.');
      },
    });
  }

  protected setActiveTab(tab: AdminTab) {
    this.activeTab.set(tab);
  }

  protected loadRequests() {
    if (!this.isAdmin()) {
      return;
    }
    this.isLoadingRequests.set(true);
    this.errorMessage.set('');
    this.titleResearchRequestsService.getAll().subscribe({
      next: (requests) => {
        this.requestSummaries.set(requests);
        this.isLoadingRequests.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.isLoadingRequests.set(false);
      },
    });
  }

  protected loadPrompts() {
    if (!this.isAdmin()) {
      return;
    }
    this.isLoadingPrompts.set(true);
    this.errorMessage.set('');
    this.titleResearchRequestsService.getLatestPrompts().subscribe({
      next: (prompts) => {
        this.promptEditors.set(
          prompts.map((prompt) => ({
            ...prompt,
            draftPrompt: prompt.prompt,
          })),
        );
        this.isLoadingPrompts.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.isLoadingPrompts.set(false);
      },
    });
  }

  protected openRequest(requestId: number) {
    this.loadingRequestId.set(requestId);
    this.errorMessage.set('');
    this.titleResearchRequestsService.getById(requestId).subscribe({
      next: (request) => {
        this.selectedRequest.set(request);
        this.loadingRequestId.set(null);
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.loadingRequestId.set(null);
      },
    });
  }

  protected updatePromptDraft(promptType: string, draftPrompt: string) {
    this.promptEditors.update((current) =>
      current.map((prompt) =>
        prompt.promptType === promptType ? { ...prompt, draftPrompt } : prompt,
      ),
    );
  }

  protected savePrompt(promptType: string) {
    const prompt = this.promptEditors().find((item) => item.promptType === promptType);
    if (!prompt || !this.canSavePrompt(prompt)) {
      return;
    }

    const nextPrompt = prompt.draftPrompt.trim();
    this.savingPromptTypes.update((current) => {
      const next = new Set(current);
      next.add(promptType);
      return next;
    });
    this.errorMessage.set('');

    this.titleResearchRequestsService
      .createPrompt({
        promptType,
        prompt: nextPrompt,
      })
      .subscribe({
        next: (savedPrompt) => {
          this.promptEditors.update((current) =>
            current.map((item) =>
              item.promptType === promptType
                ? {
                    ...savedPrompt,
                    draftPrompt: savedPrompt.prompt,
                  }
                : item,
            ),
          );
          this.savingPromptTypes.update((current) => {
            const next = new Set(current);
            next.delete(promptType);
            return next;
          });
          this.toastService.success(
            'Prompt Updated',
            `${savedPrompt.promptType} prompt saved as a new version.`,
          );
        },
        error: (error: unknown) => {
          this.savingPromptTypes.update((current) => {
            const next = new Set(current);
            next.delete(promptType);
            return next;
          });
          const message = this.toErrorMessage(error);
          this.errorMessage.set(message);
          this.toastService.error('Prompt Update Failed', message);
        },
      });
  }

  protected canSavePrompt(prompt: TitleResearchPromptEditor) {
    if (this.isLoadingPrompts() || this.isSavingPrompt(prompt.promptType)) {
      return false;
    }

    const draftPrompt = prompt.draftPrompt.trim();
    if (draftPrompt.length === 0) {
      return false;
    }

    return draftPrompt !== prompt.prompt.trim();
  }

  protected isSavingPrompt(promptType: string) {
    return this.savingPromptTypes().has(promptType);
  }

  protected canRetryRequest(request: TitleResearchRequestViewModel) {
    if (this.loadingRequestId() !== null || this.retryingRequestId() !== null) {
      return false;
    }

    if (request.status.trim().toUpperCase() === 'FAILED') {
      return true;
    }

    return request.requestSets.some(
      (requestSet) =>
        requestSet.status.trim().toUpperCase() === 'FAILED' ||
        requestSet.files.some((file) => file.status.trim().toUpperCase() === 'FAILED'),
    );
  }

  protected retryRequest(requestId: number) {
    this.retryingRequestId.set(requestId);
    this.errorMessage.set('');
    this.titleResearchRequestsService.retry(requestId).subscribe({
      next: (request) => {
        this.selectedRequest.set(request);
        this.requestSummaries.update((current) =>
          current.map((summary) =>
            summary.id === request.id
              ? {
                  ...summary,
                  status: request.status,
                  modifiedUtc: request.modifiedUtc,
                  modifiedBy: request.modifiedBy,
                  processingStartedUtc: request.processingStartedUtc,
                  processingCompletedUtc: request.processingCompletedUtc,
                }
              : summary,
          ),
        );
        this.retryingRequestId.set(null);
        this.toastService.success('Request Retried', `Request ${request.id} was reset to pending.`);
      },
      error: (error: unknown) => {
        this.retryingRequestId.set(null);
        const message = this.toErrorMessage(error);
        this.errorMessage.set(message);
        this.toastService.error('Retry Failed', message);
      },
    });
  }

  protected download(requestId: number, file: TitleResearchRequestFileViewModel) {
    this.downloadingFileIds.update((current) => {
      const next = new Set(current);
      next.add(file.id);
      return next;
    });
    this.titleResearchRequestsService.downloadFile(requestId, file.id).subscribe({
      next: (response) => {
        const fileName = this.resolveFileName(response, file.fileName);
        saveFile(response.body ?? new Blob(), fileName);
        this.downloadingFileIds.update((current) => {
          const next = new Set(current);
          next.delete(file.id);
          return next;
        });
      },
      error: (error: unknown) => {
        this.downloadingFileIds.update((current) => {
          const next = new Set(current);
          next.delete(file.id);
          return next;
        });
        const message = this.toErrorMessage(error);
        this.errorMessage.set(message);
        this.toastService.error('Download Failed', message);
      },
    });
  }

  protected isFileDownloading(fileId: number) {
    return this.downloadingFileIds().has(fileId);
  }

  protected formatTimestamp(timestamp: number) {
    return new Date(timestamp).toLocaleString();
  }

  protected formatFileSize(bytes: number) {
    if (!Number.isFinite(bytes) || bytes <= 0) {
      return '0 B';
    }
    if (bytes < 1024) {
      return `${bytes} B`;
    }
    if (bytes < 1024 * 1024) {
      return `${(bytes / 1024).toFixed(1)} KB`;
    }
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  private resolveFileName(response: HttpResponse<Blob>, fallback: string) {
    const disposition = response.headers.get('content-disposition');
    if (!disposition) {
      return fallback;
    }
    const utf8Match = disposition.match(/filename\*=UTF-8''([^;]+)/i);
    if (utf8Match && utf8Match[1]) {
      return decodeURIComponent(utf8Match[1]);
    }
    const standardMatch = disposition.match(/filename="?([^";]+)"?/i);
    if (standardMatch && standardMatch[1]) {
      return standardMatch[1];
    }
    return fallback;
  }

  private toErrorMessage(error: unknown) {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim().length > 0) {
        return error.error;
      }
      if (error.status === 0) {
        return 'Unable to reach the server.';
      }
      return error.message;
    }
    return 'Something went wrong.';
  }
}
