import { HttpErrorResponse, HttpResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import {
  FileUploadEndpointConfig,
  QueuedUploadFile,
} from 'app/components/file-upload/file-upload.models';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TitleResearchNavBar } from '../components/title-research-nav-bar';
import { TitleResearchRequestDetailHeader } from '../components/title-research-request-detail-header';
import { TitleResearchRequestRunbookCard } from '../components/title-research-request-runbook-card';
import { TitleResearchRequestSetCard } from '../components/title-research-request-set-card';
import { TitleResearchRequestSetDraftList } from '../components/title-research-request-set-draft-list';
import { TitleResearchRequestSummaryCard } from '../components/title-research-request-summary-card';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { saveFile } from '../utils/save-file';
import {
  formatTitleResearchTimestamp,
  resolveTitleResearchFileName,
} from '../utils/title-research-format';
import { getTitleResearchStatusBadgeClasses } from '../utils/title-research-status';
import {
  TitleResearchDraftFile,
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSetDraft,
  TitleResearchRequestSetViewModel,
  TitleResearchRequestSubmission,
  TitleResearchRequestSummaryViewModel,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-index',
  imports: [
    Button,
    Card,
    FormsModule,
    Icon,
    PageComponent,
    TitleResearchNavBar,
    TitleResearchRequestDetailHeader,
    TitleResearchRequestRunbookCard,
    TitleResearchRequestSetCard,
    TitleResearchRequestSetDraftList,
    TitleResearchRequestSummaryCard,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-title-research-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>

      <div class="mx-auto flex w-full max-w-5xl flex-col gap-4 p-4 md:gap-5 md:p-6">
        @if (activeTab() === 'new') {
          <app-title-research-request-set-draft-list
            [requestSets]="requestSets()"
            [isSubmitting]="isSubmitting()"
            [totalDraftFiles]="totalDraftFiles()"
            [requestSetFileUploadEndpoint]="requestSetFileUploadEndpoint"
            [canSubmit]="canSubmit()"
            (requestSetAdded)="addRequestSet()"
            (requestSetRemoved)="removeRequestSet($event)"
            (correlationKeyChanged)="updateCorrelationKey($event.localId, $event.correlationKey)"
            (filesChanged)="updateRequestSetFiles($event.localId, $event.files)"
            (draftReset)="resetDraft()"
            (submitRequested)="submit()" />
        }

        @if (activeTab() === 'history') {
          <section
            class="rounded-2xl border border-base-300 bg-base-100 px-4 py-4 shadow-sm md:px-5">
            <div class="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
              <div class="flex w-full items-center justify-between space-y-1">
                <h2 class="text-lg font-semibold text-base-content md:text-xl">
                  Title Research Sets
                </h2>
                <app-button
                  text="Refresh"
                  icon="refresh"
                  color="Ghost"
                  [disabled]="isLoadingRequests()"
                  [loading]="isLoadingRequests()"
                  (click)="loadRequests()" />
              </div>
            </div>
          </section>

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
        }

        @if (activeTab() === 'detail' && selectedRequest(); as request) {
          <app-title-research-request-detail-header
            [request]="request"
            [formattedCreatedAt]="formatTimestamp(request.createdUtc)"
            [isRefreshing]="loadingRequestId() === request.id"
            [isDisabled]="loadingRequestId() !== null"
            (backRequested)="switchTab('history')"
            (refreshRequested)="refreshSelectedRequest($event)" />

          <div class="grid grid-cols-1 gap-3">
            @for (requestSet of request.requestSets; track requestSet.id; let setIndex = $index) {
              <app-title-research-request-set-card
                [requestSet]="requestSet"
                [setIndex]="setIndex"
                [downloadingFileIds]="downloadingFileIdsArray()"
                [isRunbookDownloading]="isSetRunbookDownloading(requestSet.id)"
                [isRequestRunbookDownloading]="downloadingRequestRunbookId() !== null"
                (reviewRequested)="openFileReview(request.id, requestSet.id, $event)"
                (fileDownloadRequested)="download(request.id, $event)"
                (setRunbookRequested)="downloadSetRunbook(request.id, $event)" />
            }
          </div>

          @if (request.runbookUrl) {
            <app-title-research-request-runbook-card
              [isDownloading]="downloadingRequestRunbookId() === request.id"
              [isDisabled]="downloadingRequestRunbookId() !== null"
              (runbookRequested)="downloadRequestRunbook(request.id)" />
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
export class TitleResearchIndex implements OnInit {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly titleResearchRequestsService = inject(TitleResearchRequestsService);
  private readonly toastService = inject(ToastService);

  protected readonly requestSetFileUploadEndpoint: FileUploadEndpointConfig = {
    url: '/title-research/request-set-draft',
  };
  protected readonly isAdmin = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly isLoadingRequests = signal(false);
  protected readonly loadingRequestId = signal<number | null>(null);
  protected readonly activeTab = signal<'new' | 'history' | 'detail'>('new');
  protected readonly errorMessage = signal('');
  protected readonly selectedRequest = signal<TitleResearchRequestViewModel | null>(null);
  protected readonly requestSummaries = signal<TitleResearchRequestSummaryViewModel[]>([]);
  protected readonly requestSets = signal<TitleResearchRequestSetDraft[]>([
    { localId: crypto.randomUUID(), correlationKey: '', files: [] },
  ]);
  protected readonly downloadingFileIds = signal<Set<number>>(new Set<number>());
  protected readonly downloadingSetRunbookIds = signal<Set<number>>(new Set<number>());
  protected readonly downloadingRequestRunbookId = signal<number | null>(null);

  protected readonly totalDraftFiles = computed(() =>
    this.requestSets().reduce((total, requestSet) => total + requestSet.files.length, 0),
  );
  protected readonly downloadingFileIdsArray = computed(() =>
    Array.from(this.downloadingFileIds()),
  );

  ngOnInit() {
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        this.isAdmin.set(user.claims.includes('TITLERESEARCH_ADMIN'));
      },
    });
    this.route.url.subscribe(() => {
      this.syncFromRoute();
    });
  }

  protected switchTab(tab: 'new' | 'history' | 'detail') {
    if (tab === 'new') {
      this.router.navigate(['/title-research/new']);
      return;
    }
    if (tab === 'history') {
      this.router.navigate(['/title-research/history']);
      return;
    }
    const selectedRequest = this.selectedRequest();
    if (selectedRequest) {
      this.router.navigate(['/title-research/requests', selectedRequest.id]);
    }
  }

  protected addRequestSet() {
    this.requestSets.update((current) => [
      ...current,
      {
        localId: crypto.randomUUID(),
        correlationKey: '',
        files: [],
      },
    ]);
  }

  protected removeRequestSet(localId: string) {
    if (this.requestSets().length === 1) {
      this.toastService.warning('Request Set Required', 'At least one request set is required.');
      return;
    }
    this.requestSets.update((current) =>
      current.filter((requestSet) => requestSet.localId !== localId),
    );
  }

  protected updateCorrelationKey(localId: string, correlationKey: string) {
    this.requestSets.update((current) =>
      current.map((requestSet) =>
        requestSet.localId === localId ? { ...requestSet, correlationKey } : requestSet,
      ),
    );
  }

  protected updateRequestSetFiles(localId: string, files: QueuedUploadFile[]) {
    const drafts: TitleResearchDraftFile[] = files
      .filter((file) => file.status !== 'rejected')
      .map((file) => ({ key: file.id, file: file.file }));
    this.requestSets.update((current) =>
      current.map((requestSet) =>
        requestSet.localId === localId ? { ...requestSet, files: drafts } : requestSet,
      ),
    );
  }

  protected canSubmit() {
    if (this.isSubmitting()) {
      return false;
    }
    const sets = this.requestSets();
    if (sets.length === 0) {
      return false;
    }
    return sets.every(
      (requestSet) => requestSet.correlationKey.trim().length > 0 && requestSet.files.length > 0,
    );
  }

  protected submit() {
    if (!this.canSubmit()) {
      this.toastService.warning(
        'Incomplete Request',
        'Each request set must include a set name and at least one file.',
      );
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    const sets = this.requestSets();
    const filesByKey: Record<string, File> = {};

    const submission: TitleResearchRequestSubmission = {
      requestSets: sets.map((requestSet) => {
        const correlationKey = requestSet.correlationKey.trim();
        return {
          correlationKey,
          files: requestSet.files.map((draftFile) => {
            filesByKey[draftFile.key] = draftFile.file;
            return {
              fileName: draftFile.file.name,
              fileKey: draftFile.key,
            };
          }),
        };
      }),
    };

    this.titleResearchRequestsService.create(submission, filesByKey).subscribe({
      next: (created) => {
        this.isSubmitting.set(false);
        this.requestSets.set([{ localId: crypto.randomUUID(), correlationKey: '', files: [] }]);
        this.toastService.success('Request Submitted', `Request ${created.id} was created.`);
        this.selectedRequest.set(created);
        this.loadRequests();
        this.router.navigate(['/title-research/requests', created.id]);
      },
      error: (error: unknown) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(this.toErrorMessage(error));
      },
    });
  }

  protected resetDraft() {
    const shouldReset = window.confirm(
      'Clear all request sets and remove all selected files from this draft?',
    );
    if (!shouldReset) {
      return;
    }

    this.requestSets.set([{ localId: crypto.randomUUID(), correlationKey: '', files: [] }]);
  }

  protected loadRequests() {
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

  protected openRequest(requestId: number) {
    this.router.navigate(['/title-research/requests', requestId]);
  }

  protected refreshSelectedRequest(requestId: number) {
    this.loadRequestDetail(requestId);
  }

  protected openFileReview(requestId: number, requestSetId: number, fileId: number) {
    this.router.navigate([
      '/title-research/requests',
      requestId,
      'review',
      requestSetId,
      'files',
      fileId,
    ]);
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
        this.errorMessage.set(this.toErrorMessage(error));
      },
    });
  }

  protected downloadRequestRunbook(requestId: number) {
    this.downloadingRequestRunbookId.set(requestId);
    this.titleResearchRequestsService.downloadRequestRunbook(requestId).subscribe({
      next: (response) => {
        const fileName = this.resolveFileName(
          response,
          `title-research-request-${requestId}-runsheet.xlsx`,
        );
        saveFile(response.body ?? new Blob(), fileName);
        this.downloadingRequestRunbookId.set(null);
      },
      error: (error: unknown) => {
        this.downloadingRequestRunbookId.set(null);
        this.errorMessage.set(this.toErrorMessage(error));
      },
    });
  }

  protected downloadSetRunbook(requestId: number, requestSet: TitleResearchRequestSetViewModel) {
    this.downloadingSetRunbookIds.update((current) => {
      const next = new Set(current);
      next.add(requestSet.id);
      return next;
    });
    this.titleResearchRequestsService.downloadSetRunbook(requestId, requestSet.id).subscribe({
      next: (response) => {
        const fileName = this.resolveFileName(
          response,
          `title-research-request-${requestId}-set-${requestSet.id}-runsheet.xlsx`,
        );
        saveFile(response.body ?? new Blob(), fileName);
        this.downloadingSetRunbookIds.update((current) => {
          const next = new Set(current);
          next.delete(requestSet.id);
          return next;
        });
      },
      error: (error: unknown) => {
        this.downloadingSetRunbookIds.update((current) => {
          const next = new Set(current);
          next.delete(requestSet.id);
          return next;
        });
        this.errorMessage.set(this.toErrorMessage(error));
      },
    });
  }

  protected isFileDownloading(fileId: number) {
    return this.downloadingFileIds().has(fileId);
  }

  protected isSetRunbookDownloading(requestSetId: number) {
    return this.downloadingSetRunbookIds().has(requestSetId);
  }

  protected formatTimestamp(timestamp: number) {
    return formatTitleResearchTimestamp(timestamp);
  }

  protected getStatusBadgeClasses(status: string) {
    return getTitleResearchStatusBadgeClasses(status);
  }

  private loadRequestDetail(requestId: number) {
    this.loadingRequestId.set(requestId);
    this.errorMessage.set('');
    this.titleResearchRequestsService.getById(requestId).subscribe({
      next: (request) => {
        this.selectedRequest.set(request);
        this.activeTab.set('detail');
        this.loadingRequestId.set(null);
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.loadingRequestId.set(null);
      },
    });
  }

  private syncFromRoute() {
    const path = this.route.snapshot.routeConfig?.path ?? '';

    if (path === 'new') {
      this.activeTab.set('new');
      this.selectedRequest.set(null);
      return;
    }

    if (path === 'history') {
      this.activeTab.set('history');
      this.selectedRequest.set(null);
      if (this.requestSummaries().length === 0) {
        this.loadRequests();
      }
      return;
    }

    if (path === 'requests/:requestId') {
      const value = this.route.snapshot.paramMap.get('requestId');
      const requestId = value ? Number.parseInt(value, 10) : Number.NaN;
      if (!Number.isFinite(requestId) || requestId <= 0) {
        this.router.navigate(['/title-research/history']);
        return;
      }
      this.activeTab.set('detail');
      if (this.requestSummaries().length === 0) {
        this.loadRequests();
      }
      this.loadRequestDetail(requestId);
      return;
    }

    this.router.navigate(['/title-research/new']);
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
