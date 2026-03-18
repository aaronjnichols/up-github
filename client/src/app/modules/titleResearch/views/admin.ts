import { HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TitleResearchAdminRequestDetail } from '../components/title-research-admin-request-detail';
import { TitleResearchNavBar } from '../components/title-research-nav-bar';
import {
  TitleResearchPromptEditor,
  TitleResearchPromptEditorCard,
} from '../components/title-research-prompt-editor-card';
import { TitleResearchRequestSummaryCard } from '../components/title-research-request-summary-card';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { saveFile } from '../utils/save-file';
import { resolveTitleResearchFileName } from '../utils/title-research-format';
import { canRetryTitleResearchRequest } from '../utils/title-research-status';
import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSummaryViewModel,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';

type AdminTab = 'requests' | 'prompts';

@Component({
  selector: 'app-title-research-admin',
  imports: [
    Button,
    Card,
    Icon,
    PageComponent,
    TitleResearchAdminRequestDetail,
    TitleResearchNavBar,
    TitleResearchPromptEditorCard,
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
              <app-title-research-admin-request-detail
                [request]="request"
                [downloadingFileIds]="downloadingFileIdsArray()"
                [isRefreshing]="loadingRequestId() === request.id"
                [isRetrying]="retryingRequestId() === request.id"
                [retryingFileId]="retryingFileId()"
                [isActionsDisabled]="hasPendingRequestAction()"
                (backRequested)="closeRequest()"
                (refreshRequested)="refreshRequestDetail($event)"
                (retryRequested)="retryRequest($event)"
                (fileDownloadRequested)="download(request.id, $event)"
                (fileRetryRequested)="retryFile(request.id, $event)" />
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
                  <app-title-research-prompt-editor-card
                    [prompt]="prompt"
                    [isSaving]="isSavingPrompt(prompt.promptType)"
                    [canSave]="canSavePrompt(prompt)"
                    (draftChanged)="updatePromptDraft($event.promptType, $event.draftPrompt)"
                    (saveRequested)="savePrompt($event)" />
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
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly titleResearchRequestsService = inject(TitleResearchRequestsService);
  private readonly toastService = inject(ToastService);

  protected readonly isAdmin = signal(false);
  protected readonly activeTab = signal<AdminTab>('requests');
  protected readonly isLoadingRequests = signal(false);
  protected readonly isLoadingPrompts = signal(false);
  protected readonly loadingRequestId = signal<number | null>(null);
  protected readonly retryingRequestId = signal<number | null>(null);
  protected readonly retryingFileId = signal<number | null>(null);
  protected readonly errorMessage = signal('');
  protected readonly selectedRequest = signal<TitleResearchRequestViewModel | null>(null);
  protected readonly requestSummaries = signal<TitleResearchRequestSummaryViewModel[]>([]);
  protected readonly promptEditors = signal<TitleResearchPromptEditor[]>([]);
  protected readonly savingPromptTypes = signal<Set<string>>(new Set<string>());
  protected readonly downloadingFileIds = signal<Set<number>>(new Set<number>());

  protected readonly downloadingFileIdsArray = computed(() =>
    Array.from(this.downloadingFileIds()),
  );
  protected readonly hasPendingRequestAction = computed(
    () =>
      this.loadingRequestId() !== null ||
      this.retryingRequestId() !== null ||
      this.retryingFileId() !== null,
  );

  ngOnInit() {
    this.route.url.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      if (this.isAdmin()) {
        this.syncFromRoute();
      }
    });
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        const admin = user.claims.includes('TITLERESEARCH_ADMIN');
        this.isAdmin.set(admin);
        if (admin) {
          this.loadPrompts();
          this.syncFromRoute();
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
    this.router.navigate(['/title-research/admin/requests', requestId]);
  }

  protected closeRequest() {
    this.router.navigate(['/title-research/admin']);
  }

  protected refreshRequestDetail(requestId: number) {
    this.loadRequestDetail(requestId);
  }

  private loadRequestDetail(requestId: number) {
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

  private syncFromRoute() {
    const path = this.route.snapshot.routeConfig?.path ?? 'admin';

    if (path === 'admin') {
      this.selectedRequest.set(null);
      if (this.requestSummaries().length === 0) {
        this.loadRequests();
      }
      return;
    }

    if (path === 'admin/requests/:requestId') {
      const value = this.route.snapshot.paramMap.get('requestId');
      const requestId = value ? Number.parseInt(value, 10) : Number.NaN;
      if (!Number.isFinite(requestId) || requestId <= 0) {
        this.router.navigate(['/title-research/admin']);
        return;
      }
      if (this.requestSummaries().length === 0) {
        this.loadRequests();
      }
      this.loadRequestDetail(requestId);
      return;
    }

    this.router.navigate(['/title-research/admin']);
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
    if (this.hasPendingRequestAction()) {
      return false;
    }

    if (request.status.trim().toUpperCase() === 'FAILED') {
      return true;
    }

    return canRetryTitleResearchRequest(request.requestSets);
  }

  protected retryRequest(requestId: number) {
    this.retryingRequestId.set(requestId);
    this.errorMessage.set('');
    this.titleResearchRequestsService.retry(requestId).subscribe({
      next: (request) => {
        this.selectedRequest.set(request);
        this.updateRequestSummary(request);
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

  protected retryFile(requestId: number, file: TitleResearchRequestFileViewModel) {
    this.retryingFileId.set(file.id);
    this.errorMessage.set('');
    this.titleResearchRequestsService.retryFile(requestId, file.requestSetId, file.id).subscribe({
      next: (request) => {
        this.selectedRequest.set(request);
        this.updateRequestSummary(request);
        this.retryingFileId.set(null);
        this.toastService.success('Document Retried', `${file.fileName} was reset to pending.`);
      },
      error: (error: unknown) => {
        this.retryingFileId.set(null);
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

  private updateRequestSummary(request: TitleResearchRequestViewModel) {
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
  }

  private resolveFileName(response: HttpResponse<Blob>, fallback: string) {
    return resolveTitleResearchFileName(response, fallback);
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
