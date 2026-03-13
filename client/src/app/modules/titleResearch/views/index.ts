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
import { FileUpload } from 'app/components/file-upload/file-upload';
import {
  FileUploadEndpointConfig,
  QueuedUploadFile,
} from 'app/components/file-upload/file-upload.models';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { PageComponent } from 'app/components/page/page';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TitleResearchNavBar } from '../components/title-research-nav-bar';
import { TitleResearchRequestSummaryCard } from '../components/title-research-request-summary-card';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { saveFile } from '../utils/save-file';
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
    FileUpload,
    FormsModule,
    Icon,
    InputText,
    PageComponent,
    TitleResearchNavBar,
    TitleResearchRequestSummaryCard,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-title-research-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>

      <div class="mx-auto flex w-full max-w-5xl flex-col gap-4 p-4 md:gap-5 md:p-6">
        @if (activeTab() === 'new') {
          <section
            class="rounded-2xl border border-base-300 bg-base-100 px-4 py-4 shadow-sm md:px-5">
            <div class="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
              <div class="space-y-2">
                <div class="space-y-1">
                  <h2 class="text-lg font-semibold text-base-content md:text-xl">
                    Submit Title Research Sets
                  </h2>
                  <p class="max-w-2xl text-sm leading-6 text-base-content/70">
                    Organize documents by request set, then submit everything together as one
                    request.
                  </p>
                </div>
              </div>
            </div>
          </section>

          <div class="flex flex-col gap-3">
            @for (requestSet of requestSets(); track requestSet.localId; let index = $index) {
              <app-card
                classes="border-base-300 bg-base-100 shadow-sm"
                bodyClasses="gap-3 p-4 md:p-5"
                [hoverable]="false">
                <div class="flex flex-col gap-3">
                  <div class="flex items-start justify-between gap-4">
                    <div class="space-y-1">
                      <div class="flex items-center gap-2">
                        <div
                          class="badge badge-outline border-base-300 bg-base-200 px-2.5 py-1 badge-sm text-[11px] font-semibold tracking-[0.16em] text-base-content/60 uppercase">
                          Set {{ index + 1 }}
                        </div>
                        <div class="text-xs text-base-content/55">
                          {{ requestSet.files.length }} file(s)
                        </div>
                      </div>
                      <div class="text-sm text-base-content/65">
                        Group related parcels, legal descriptions, or exhibits together.
                      </div>
                    </div>
                    <app-button
                      text=""
                      icon="delete"
                      title="Remove Request Set"
                      color="Ghost"
                      size="Small"
                      [disabled]="isSubmitting() || requestSets().length === 1"
                      (click)="removeRequestSet(requestSet.localId)" />
                  </div>

                  <div
                    class="grid gap-3 lg:grid-cols-[minmax(0,240px),minmax(0,1fr)] lg:items-start">
                    <app-input-text
                      label="Set Name"
                      placeholder="Parcel A"
                      inputClasses="input-sm"
                      [disabled]="isSubmitting()"
                      [required]="true"
                      [ngModel]="requestSet.correlationKey"
                      (ngModelChange)="updateCorrelationKey(requestSet.localId, $event)" />

                    <app-file-upload
                      [endpoint]="requestSetFileUploadEndpoint"
                      [accept]="'.pdf,application/pdf'"
                      [allowDirectories]="false"
                      [disabled]="isSubmitting()"
                      [compact]="true"
                      [showUploadAction]="false"
                      [browseLabel]="'Choose Files'"
                      [dropLabel]="'Drop PDF files for this set'"
                      [hintText]="'PDF files stay local until you submit the full request.'"
                      (queueChanged)="updateRequestSetFiles(requestSet.localId, $event)" />
                  </div>
                </div>
              </app-card>
            }

            <div
              class="flex flex-col gap-3 rounded-2xl border border-base-300 bg-base-100 px-4 py-3 shadow-sm sm:flex-row sm:items-center sm:justify-between">
              <div class="flex flex-wrap items-center gap-2 text-sm text-base-content/70">
                <span class="font-medium text-base-content">Request sets</span>
                <span
                  class="badge badge-outline border-base-300 bg-base-200 px-2 py-1 text-xs badge-sm">
                  {{ requestSets().length }} total
                </span>
                <span
                  class="badge badge-outline border-base-300 bg-base-200 px-2 py-1 text-xs badge-sm">
                  {{ totalDraftFiles() }} file(s)
                </span>
              </div>
              <app-button
                text="Add Request Set"
                icon="add"
                color="Primary"
                classes="btn-soft"
                size="Small"
                [disabled]="isSubmitting()"
                (click)="addRequestSet()" />
            </div>
          </div>

          <div class="sticky bottom-0 z-10 mt-1">
            <div
              class="mx-auto flex w-full max-w-5xl items-center justify-between gap-3 rounded-2xl border border-base-300 bg-base-100 px-4 py-3 shadow-xl">
              <app-button
                text="Reset"
                icon="restart_alt"
                color="Ghost"
                size="Small"
                [disabled]="isSubmitting()"
                (click)="resetDraft()" />
              <app-button
                text="Submit Request"
                icon="upload"
                color="Primary"
                size="Small"
                [loading]="isSubmitting()"
                [disabled]="!canSubmit()"
                (click)="submit()" />
            </div>
          </div>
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
          <div class="flex items-center justify-between gap-3">
            <app-button
              text="Back to History"
              icon="arrow_back"
              color="Ghost"
              (click)="switchTab('history')" />
            <app-button
              text="Refresh Detail"
              icon="refresh"
              color="Ghost"
              [loading]="loadingRequestId() === request.id"
              [disabled]="loadingRequestId() !== null"
              (click)="refreshSelectedRequest(request.id)" />
          </div>

          <app-card
            classes="border border-base-300/80 bg-gradient-to-br from-base-100 via-base-100 to-base-200/35 shadow-sm"
            [hoverable]="false">
            <div class="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
              <div class="space-y-2">
                <div class="text-lg font-semibold tracking-tight">{{ request.name }}</div>
                <div class="flex flex-wrap items-center gap-2 text-sm text-base-content/70">
                  @if (request.status.trim().toUpperCase() !== 'COMPLETED') {
                    <span class="badge badge-sm" [class]="getStatusBadgeClasses(request.status)">
                      {{ request.status }}
                    </span>
                  }
                  <span
                    class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 text-xs font-medium">
                    {{ request.requestSets.length }} set(s)
                  </span>
                </div>
              </div>
              <div class="text-xs text-base-content/55 md:text-right">
                Created {{ formatTimestamp(request.createdUtc) }} by {{ request.createdBy }}
              </div>
            </div>
          </app-card>

          <div class="grid grid-cols-1 gap-3">
            @for (requestSet of request.requestSets; track requestSet.id; let setIndex = $index) {
              <app-card
                classes="border border-base-300/80 bg-base-100 shadow-sm"
                bodyClasses="gap-3 p-4"
                [hoverable]="false">
                <div class="flex flex-col gap-3">
                  <div class="flex flex-col gap-3 lg:flex-row lg:items-start lg:justify-between">
                    <div class="min-w-0 space-y-2">
                      <div class="flex flex-wrap items-center gap-2">
                        <span
                          class="badge badge-outline border-base-300 bg-base-200/70 px-2 py-1 text-[11px] font-semibold tracking-[0.16em] text-base-content/60 uppercase">
                          Set {{ setIndex + 1 }}
                        </span>
                        <div class="truncate text-base font-semibold tracking-tight">
                          {{ requestSet.name }}
                        </div>
                      </div>
                      <div class="flex flex-wrap items-center gap-2 text-xs text-base-content/65">
                        @if (requestSet.status.trim().toUpperCase() !== 'COMPLETED') {
                          <span
                            class="badge badge-sm"
                            [class]="getStatusBadgeClasses(requestSet.status)">
                            {{ requestSet.status }}
                          </span>
                        }
                        @if (
                          requestSet.status === 'COMPLETED' &&
                          shouldShowPendingReviewStatus(requestSet.reviewStatus)
                        ) {
                          <span
                            class="rounded-full border border-warning/20 bg-warning/10 px-2.5 py-1 font-medium text-warning-content">
                            Pending Review
                          </span>
                        } @else if (shouldShowCompletedReviewStatus(requestSet.reviewStatus)) {
                          <span
                            class="inline-flex size-7 items-center justify-center rounded-full border border-success/25 bg-success/12 text-success"
                            title="Reviewed">
                            <app-icon iconCode="check_circle" />
                          </span>
                        } @else if (
                          shouldShowReviewStatusBadge(requestSet.status, requestSet.reviewStatus)
                        ) {
                          <span
                            class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 font-medium">
                            {{ requestSet.reviewStatus }}
                          </span>
                        }
                        <span
                          class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 font-medium">
                          {{ requestSet.files.length }} file(s)
                        </span>
                        @if (requestSet.reviewableFileCount > 0) {
                          <span
                            class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 font-medium">
                            {{ requestSet.reviewedFileCount }}/{{ requestSet.reviewableFileCount }}
                            reviewed
                          </span>
                        }
                      </div>
                    </div>
                    <div class="flex flex-wrap items-center justify-end gap-2">
                      @if (getPrimaryReviewFile(requestSet); as reviewFile) {
                        <app-button
                          text="Review Set"
                          icon="fact_check"
                          color="Primary"
                          classes="btn-soft"
                          size="Small"
                          (click)="openFileReview(request.id, requestSet.id, reviewFile.id)" />
                      }
                      @if (
                        requestSet.status.trim().toUpperCase() === 'COMPLETED' &&
                        requestSet.outputUrl
                      ) {
                        <app-button
                          text="Download Runbook"
                          icon="download"
                          color="Primary"
                          classes="btn-soft"
                          size="Small"
                          [loading]="isSetRunbookDownloading(requestSet.id)"
                          [disabled]="
                            isSetRunbookDownloading(requestSet.id) ||
                            downloadingRequestRunbookId() !== null
                          "
                          (click)="downloadSetRunbook(request.id, requestSet)" />
                      }
                    </div>
                  </div>

                  <div class="grid gap-2">
                    @for (file of requestSet.files; track file.id) {
                      <div
                        class="rounded-2xl border border-base-300/80 bg-base-200/20 px-3 py-3 transition-colors hover:border-base-300 hover:bg-base-200/35">
                        <div
                          class="flex flex-col gap-2 lg:flex-row lg:items-center lg:justify-between">
                          <div class="min-w-0 space-y-2">
                            <a
                              class="link truncate text-sm font-semibold link-primary link-hover"
                              href=""
                              [class.pointer-events-none]="isFileDownloading(file.id)"
                              [class.opacity-60]="isFileDownloading(file.id)"
                              (click)="$event.preventDefault(); download(request.id, file)">
                              {{ file.fileName }}
                            </a>
                            <div
                              class="flex flex-wrap items-center gap-2 text-xs text-base-content/65">
                              @if (file.status.trim().toUpperCase() !== 'COMPLETED') {
                                <span
                                  class="badge badge-sm"
                                  [class]="getStatusBadgeClasses(file.status)">
                                  {{ file.status }}
                                </span>
                              }
                              @if (
                                file.canReview && shouldShowPendingReviewStatus(file.reviewStatus)
                              ) {
                                <span
                                  class="rounded-full border border-warning/20 bg-warning/10 px-2.5 py-1 font-medium text-warning-content">
                                  Pending Review
                                </span>
                              } @else if (
                                file.canReview && shouldShowCompletedReviewStatus(file.reviewStatus)
                              ) {
                                <span
                                  class="inline-flex size-6 items-center justify-center rounded-full border border-success/25 bg-success/12 text-success"
                                  title="Reviewed">
                                  <app-icon iconCode="check_circle" />
                                </span>
                              } @else if (
                                file.canReview &&
                                shouldShowReviewStatusBadge(file.status, file.reviewStatus)
                              ) {
                                <span
                                  class="rounded-full border border-base-300 bg-base-100 px-2.5 py-1 font-medium">
                                  {{ file.reviewStatus }}
                                </span>
                              }
                              <span
                                class="rounded-full border border-base-300 bg-base-100 px-2.5 py-1 font-medium">
                                {{ file.fileType }}
                              </span>
                              <span
                                class="rounded-full border border-base-300 bg-base-100 px-2.5 py-1 font-medium">
                                {{ formatFileSize(file.fileSize) }}
                              </span>
                            </div>
                            @if (file.status.trim().toUpperCase() === 'FAILED' && file.log) {
                              <div class="grid gap-1 text-xs">
                                <div
                                  class="font-semibold tracking-[0.16em] text-base-content/60 uppercase">
                                  Log
                                </div>
                                <div
                                  class="rounded-xl border border-error/25 bg-error/10 px-2.5 py-2 whitespace-pre-wrap text-base-content/80">
                                  {{ file.log }}
                                </div>
                              </div>
                            }
                          </div>
                          <div class="flex items-center justify-end gap-2">
                            @if (file.canReview) {
                              <app-button
                                text="Review File"
                                icon="edit_note"
                                color="Primary"
                                classes="btn-soft"
                                size="Small"
                                (click)="openFileReview(request.id, requestSet.id, file.id)" />
                            }
                          </div>
                        </div>
                      </div>
                    }
                  </div>
                </div>
              </app-card>
            }
          </div>

          @if (request.runbookUrl) {
            <app-card
              classes="overflow-hidden border border-primary/20 bg-base-100 shadow-md"
              bodyClasses="gap-3 p-4 md:p-5"
              [hoverable]="false">
              <div class="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
                <div class="space-y-1">
                  <div class="text-xs font-semibold tracking-[0.22em] text-primary uppercase">
                    Request Export
                  </div>
                  <div class="text-lg font-semibold tracking-tight text-base-content">
                    Download the full request runbook
                  </div>
                  <div class="max-w-2xl text-sm leading-6 text-base-content/70">
                    Export one workbook with the reviewed data from every file across every set in
                    this request.
                  </div>
                </div>
                <app-button
                  text="Download Full Runbook"
                  icon="download"
                  color="Primary"
                  classes="btn-wide shadow-sm"
                  [loading]="downloadingRequestRunbookId() === request.id"
                  [disabled]="downloadingRequestRunbookId() !== null"
                  (click)="downloadRequestRunbook(request.id)" />
              </div>
            </app-card>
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

  protected getStatusBadgeClasses(status: string) {
    switch (status.trim().toUpperCase()) {
      case 'COMPLETED':
      case 'COMPLETE':
      case 'SUCCEEDED':
      case 'SUCCESS':
        return 'badge-success badge-soft';
      case 'PROCESSING':
      case 'IN PROGRESS':
      case 'RUNNING':
        return 'badge-info badge-soft';
      case 'PENDING':
      case 'QUEUED':
      case 'NEW':
        return 'badge-warning badge-soft';
      case 'FAILED':
      case 'ERROR':
      case 'REJECTED':
        return 'badge-error badge-soft';
      default:
        return 'badge-outline';
    }
  }

  protected getPrimaryReviewFile(requestSet: TitleResearchRequestSetViewModel) {
    return (
      requestSet.files.find(
        (file) => file.canReview && file.reviewStatus.trim().toUpperCase() !== 'REVIEWED',
      ) ?? requestSet.files.find((file) => file.canReview)
    );
  }

  protected shouldShowReviewStatusBadge(status: string, reviewStatus: string) {
    const normalizedStatus = status.trim().toUpperCase();
    const normalizedReviewStatus = reviewStatus.trim().toUpperCase();

    if (normalizedReviewStatus.length === 0) {
      return false;
    }

    if (normalizedReviewStatus === normalizedStatus) {
      return false;
    }

    return !['COMPLETED', 'COMPLETE', 'SUCCEEDED', 'SUCCESS'].includes(normalizedStatus);
  }

  protected shouldShowPendingReviewStatus(reviewStatus: string) {
    return reviewStatus.trim().toUpperCase() === 'PENDING';
  }

  protected shouldShowCompletedReviewStatus(reviewStatus: string) {
    return reviewStatus.trim().toUpperCase() === 'REVIEWED';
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
