import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { PageComponent } from 'app/components/page/page';
import { PdfViewer, PdfViewerBoundingBox } from 'app/components/pdf-viewer/pdf-viewer';
import { TextArea } from 'app/components/textarea/textarea';
import { ToastService } from 'app/components/toast/toast.service';
import { environment } from 'environments/environment';
import { TitleResearchNavBar } from '../components/title-research-nav-bar';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import {
  TitleResearchExtractionResponse,
  TitleResearchFieldBoundingBoxes,
  TitleResearchFileReviewViewModel,
  TitleResearchRecord,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';

type TitleResearchFieldKey =
  | 'instrument'
  | 'book'
  | 'page'
  | 'reception'
  | 'document_date'
  | 'filing_date'
  | 'grantor'
  | 'grantee'
  | 'legal_description'
  | 'comments';

type TitleResearchRecordForm = FormGroup<{
  instrument: FormControl<string>;
  book: FormControl<string>;
  page: FormControl<string>;
  reception: FormControl<string>;
  document_date: FormControl<string>;
  filing_date: FormControl<string>;
  grantor: FormControl<string>;
  grantee: FormControl<string>;
  legal_description: FormControl<string>;
  comments: FormControl<string>;
}>;

type TitleResearchFieldDefinition = {
  key: TitleResearchFieldKey;
  label: string;
  multiline?: boolean;
  rows?: number;
  placeholder?: string;
};

type TitleResearchReviewTarget = {
  requestId: number;
  requestSetId: number;
  fileId: number;
};

@Component({
  selector: 'app-title-research-review',
  imports: [
    Button,
    Card,
    Icon,
    InputText,
    PageComponent,
    PdfViewer,
    ReactiveFormsModule,
    TextArea,
    TitleResearchNavBar,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-title-research-nav-bar [isAdmin]="false" />
      </ng-template>

      <div class="mx-auto flex h-full min-h-0 w-full flex-col gap-4 p-4 md:p-6">
        @if (isLoading()) {
          <div class="flex justify-center p-10">
            <span class="loading loading-lg loading-spinner"></span>
          </div>
        } @else if (review(); as reviewModel) {
          <div class="grid h-full min-h-0 gap-4 xl:grid-cols-[minmax(0,500px)_minmax(0,1fr)]">
            <div class="flex h-full min-h-0 flex-col gap-4 xl:max-w-[500px]">
              <app-card classes="bg-base-100 shadow-md shrink-0" [hoverable]="false">
                <div class="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
                  <div class="space-y-1">
                    <div class="text-lg font-semibold">{{ reviewModel.file.fileName }}</div>
                    <div class="flex flex-wrap items-center gap-2 text-sm opacity-70">
                      <span
                        class="badge badge-sm"
                        [class]="getStatusBadgeClasses(reviewModel.file.status)">
                        {{ reviewModel.file.status }}
                      </span>
                      @if (
                        shouldShowReviewStatusBadge(
                          reviewModel.file.status,
                          reviewModel.file.reviewStatus
                        )
                      ) {
                        <span
                          class="badge badge-sm"
                          [class]="getStatusBadgeClasses(reviewModel.file.reviewStatus)">
                          {{ reviewModel.file.reviewStatus }}
                        </span>
                      }
                      <span>{{ reviewModel.requestSet.name }}</span>
                    </div>
                  </div>
                  <div class="text-right text-xs opacity-60">
                    <div>
                      Reviewed {{ reviewModel.requestSet.reviewedFileCount }} of
                      {{ reviewModel.requestSet.reviewableFileCount }} file(s)
                    </div>
                    @if (reviewModel.file.reviewedUtc) {
                      <div>Last reviewed {{ formatTimestamp(reviewModel.file.reviewedUtc) }}</div>
                    }
                  </div>
                </div>
              </app-card>

              @if (recordsArray.length === 0) {
                <app-card classes="bg-base-100 shadow-md shrink-0" [hoverable]="false">
                  <div class="flex items-center gap-3 text-sm opacity-75">
                    <app-icon iconCode="info" />
                    <span
                      >All extracted rows were removed. Mark the file reviewed to save these changes
                      and continue.</span
                    >
                  </div>
                </app-card>
              } @else {
                <form
                  class="flex h-full min-h-0 flex-col gap-4 overflow-y-auto pr-1"
                  [formGroup]="form">
                  @for (
                    recordGroup of recordsArray.controls;
                    track recordIndex;
                    let recordIndex = $index
                  ) {
                    <app-card classes="bg-base-100 shadow-md shrink-0" [hoverable]="false">
                      <div class="flex flex-col gap-4">
                        <div class="flex items-center justify-between gap-3">
                          <div class="text-base font-semibold">Record {{ recordIndex + 1 }}</div>
                          <app-button
                            text="Remove Row"
                            icon="delete"
                            color="Ghost"
                            size="Small"
                            [disabled]="isSaving() || isCompleting()"
                            (click)="removeRecord(recordIndex)" />
                        </div>

                        <div class="flex flex-col gap-3">
                          @for (field of fieldDefinitions; track field.key) {
                            <div
                              class="rounded-xl border border-base-300 p-3 transition-colors"
                              [class.border-primary]="isFieldSelected(recordIndex, field.key)"
                              (focusin)="selectField(recordIndex, field.key)">
                              @if (field.multiline) {
                                <app-textarea
                                  [label]="field.label"
                                  [rows]="field.rows ?? 4"
                                  [formControl]="getRecordControl(recordIndex, field.key)"
                                  [placeholder]="field.placeholder ?? ''" />
                              } @else {
                                <app-input-text
                                  [label]="field.label"
                                  [formControl]="getRecordControl(recordIndex, field.key)"
                                  [placeholder]="field.placeholder ?? ''"
                                  [autofocus]="recordIndex === 0 && field.key === 'instrument'" />
                              }
                            </div>
                          }
                        </div>
                      </div>
                    </app-card>
                  }
                </form>
              }

              <div class="mt-auto flex shrink-0 flex-wrap items-center justify-between gap-2 pt-2">
                <app-button
                  text="Back to Request"
                  icon="arrow_back"
                  color="Ghost"
                  (click)="goBackToRequest()" />
                <app-button
                  [text]="markReviewedButtonText()"
                  icon="task_alt"
                  color="Primary"
                  [loading]="isCompleting()"
                  [disabled]="!canMarkReviewed()"
                  (click)="markReviewed()" />
              </div>
            </div>

            <div class="h-full min-h-0 min-w-0">
              <div class="h-full min-h-0 min-w-0">
                <app-card classes="bg-base-100 shadow-md h-full min-h-0" [hoverable]="false">
                  <div class="flex shrink-0 items-center justify-between gap-3 pb-2">
                    <div class="space-y-1">
                      <div class="text-xs opacity-50">
                        @if (selectedBoundingBox()) {
                          Page {{ viewerPage() }} with selected field overlay
                        } @else {
                          No bounding box available for the selected field
                        }
                      </div>
                    </div>
                    <div class="text-xs opacity-50">
                      @if (isDraftSaved()) {
                        Draft saved
                      } @else {
                        Unsaved changes
                      }
                    </div>
                  </div>
                  <div class="flex h-full min-h-0 flex-1 flex-col overflow-hidden">
                    <app-pdf-viewer
                      class="h-full min-h-0"
                      [url]="pdfUrl()"
                      [pageNumber]="viewerPage()"
                      [showBoxesToggle]="true"
                      [bbox]="selectedBoundingBox()" />
                  </div>
                </app-card>
              </div>
            </div>
          </div>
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
export class TitleResearchReview {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly titleResearchRequestsService = inject(TitleResearchRequestsService);
  private readonly toastService = inject(ToastService);

  protected readonly form = new FormGroup({
    records: new FormArray<TitleResearchRecordForm>([]),
  });
  protected readonly fieldDefinitions: readonly TitleResearchFieldDefinition[] = [
    { key: 'instrument', label: 'Instrument' },
    { key: 'book', label: 'Book' },
    { key: 'page', label: 'Page' },
    { key: 'reception', label: 'Reception' },
    { key: 'document_date', label: 'Document Date', placeholder: 'YYYY-MM-DD' },
    { key: 'filing_date', label: 'Filing Date', placeholder: 'YYYY-MM-DD' },
    { key: 'grantor', label: 'Grantor' },
    { key: 'grantee', label: 'Grantee' },
    { key: 'legal_description', label: 'Legal Description', multiline: true, rows: 4 },
    { key: 'comments', label: 'Comments', multiline: true, rows: 3 },
  ];
  protected readonly isLoading = signal(true);
  protected readonly isSaving = signal(false);
  protected readonly isCompleting = signal(false);
  protected readonly isDraftSaved = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly review = signal<TitleResearchFileReviewViewModel | null>(null);
  protected readonly requestDetail = signal<TitleResearchRequestViewModel | null>(null);
  protected readonly recordBoundingBoxes = signal<TitleResearchFieldBoundingBoxes[]>([]);
  protected readonly viewerPage = signal(1);
  protected readonly activeRecordIndex = signal<number | null>(null);
  protected readonly activeFieldKey = signal<TitleResearchFieldKey | null>(null);
  protected readonly isInitializingForm = signal(false);

  protected readonly recordsArray = this.form.controls.records;
  protected readonly pdfUrl = computed(() => {
    const reviewModel = this.review();
    if (!reviewModel) {
      return '';
    }
    return this.resolveDownloadUrl(reviewModel.file.downloadUrl);
  });
  protected readonly selectedBoundingBox = computed<PdfViewerBoundingBox | null>(() => {
    const recordIndex = this.activeRecordIndex();
    const fieldKey = this.activeFieldKey();
    if (recordIndex === null || fieldKey === null) {
      return null;
    }

    const boxes = this.recordBoundingBoxes()[recordIndex];
    const box = boxes?.[fieldKey];
    if (!box) {
      return null;
    }

    return {
      page: box.page,
      x: box.x,
      y: box.y,
      width: box.width,
      height: box.height,
      x1: box.x1,
      y1: box.y1,
      x2: box.x2,
      y2: box.y2,
    };
  });
  protected readonly canSave = computed(
    () => this.review() !== null && !this.isLoading() && !this.isSaving() && !this.isCompleting(),
  );
  protected readonly canMarkReviewed = computed(
    () => this.review() !== null && !this.isLoading() && !this.isSaving() && !this.isCompleting(),
  );
  protected readonly nextReviewTarget = computed<TitleResearchReviewTarget | null>(() => {
    const reviewModel = this.review();
    const requestDetail = this.requestDetail();
    if (!reviewModel || !requestDetail) {
      return null;
    }

    let currentFileFound = false;
    for (const requestSet of requestDetail.requestSets) {
      for (const file of requestSet.files) {
        if (requestSet.id === reviewModel.requestSetId && file.id === reviewModel.file.id) {
          currentFileFound = true;
          continue;
        }

        if (!currentFileFound) {
          continue;
        }

        if (file.canReview && file.reviewStatus.trim().toUpperCase() !== 'REVIEWED') {
          return {
            requestId: requestDetail.id,
            requestSetId: requestSet.id,
            fileId: file.id,
          };
        }
      }
    }

    return null;
  });
  protected readonly markReviewedButtonText = computed(() =>
    this.nextReviewTarget() ? 'Mark Reviewed and Continue' : 'Mark Reviewed',
  );

  constructor() {
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      if (!this.isInitializingForm()) {
        this.isDraftSaved.set(false);
      }
    });

    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const requestId = Number.parseInt(params.get('requestId') ?? '', 10);
      const requestSetId = Number.parseInt(params.get('requestSetId') ?? '', 10);
      const fileId = Number.parseInt(params.get('fileId') ?? '', 10);

      if (
        !Number.isFinite(requestId) ||
        !Number.isFinite(requestSetId) ||
        !Number.isFinite(fileId) ||
        requestId <= 0 ||
        requestSetId <= 0 ||
        fileId <= 0
      ) {
        this.router.navigate(['/title-research/history']);
        return;
      }

      this.loadReview(requestId, requestSetId, fileId);
    });
  }

  protected goBackToRequest() {
    const reviewModel = this.review();
    if (!reviewModel) {
      this.router.navigate(['/title-research/history']);
      return;
    }

    this.router.navigate(['/title-research/requests', reviewModel.requestId]);
  }

  protected getRecordControl(recordIndex: number, fieldKey: TitleResearchFieldKey) {
    return this.recordsArray.at(recordIndex).controls[fieldKey];
  }

  protected selectField(recordIndex: number, fieldKey: TitleResearchFieldKey) {
    this.activeRecordIndex.set(recordIndex);
    this.activeFieldKey.set(fieldKey);
    const boundingBox = this.recordBoundingBoxes()[recordIndex]?.[fieldKey];
    if (boundingBox?.page) {
      this.viewerPage.set(boundingBox.page);
    }
  }

  protected isFieldSelected(recordIndex: number, fieldKey: TitleResearchFieldKey) {
    return this.activeRecordIndex() === recordIndex && this.activeFieldKey() === fieldKey;
  }

  protected removeRecord(recordIndex: number) {
    this.recordsArray.removeAt(recordIndex);
    this.recordBoundingBoxes.update((current) =>
      current.filter((_, index) => index !== recordIndex),
    );

    if (this.activeRecordIndex() === recordIndex) {
      this.activeRecordIndex.set(null);
      this.activeFieldKey.set(null);
    } else if (this.activeRecordIndex() !== null && this.activeRecordIndex()! > recordIndex) {
      this.activeRecordIndex.update((current) => (current === null ? null : current - 1));
    }
  }

  protected save() {
    const reviewModel = this.review();
    if (!reviewModel || this.isSaving()) {
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set('');

    this.titleResearchRequestsService
      .saveFileReview(reviewModel.requestId, reviewModel.requestSetId, reviewModel.file.id, {
        correctedExtraction: this.buildPayload(),
      })
      .subscribe({
        next: (updatedReview) => {
          this.applyReview(updatedReview);
          this.isSaving.set(false);
          this.toastService.success('Draft Saved', 'Corrections were saved for this file.');
        },
        error: (error: unknown) => {
          this.isSaving.set(false);
          this.errorMessage.set(this.toErrorMessage(error));
        },
      });
  }

  protected markReviewed() {
    const reviewModel = this.review();
    if (!reviewModel || !this.canMarkReviewed()) {
      return;
    }
    const nextReviewTarget = this.nextReviewTarget();

    this.isCompleting.set(true);
    this.isSaving.set(true);
    this.errorMessage.set('');

    this.titleResearchRequestsService
      .saveFileReview(reviewModel.requestId, reviewModel.requestSetId, reviewModel.file.id, {
        correctedExtraction: this.buildPayload(),
      })
      .subscribe({
        next: () => {
          this.titleResearchRequestsService
            .completeFileReview(
              reviewModel.requestId,
              reviewModel.requestSetId,
              reviewModel.file.id,
            )
            .subscribe({
              next: () => {
                this.isSaving.set(false);
                this.isCompleting.set(false);
                this.toastService.success('File Reviewed', 'The file was marked reviewed.');
                if (nextReviewTarget) {
                  this.router.navigate([
                    '/title-research/requests',
                    nextReviewTarget.requestId,
                    'review',
                    nextReviewTarget.requestSetId,
                    'files',
                    nextReviewTarget.fileId,
                  ]);
                  return;
                }
                this.router.navigate(['/title-research/requests', reviewModel.requestId]);
              },
              error: (error: unknown) => {
                this.isSaving.set(false);
                this.isCompleting.set(false);
                this.errorMessage.set(this.toErrorMessage(error));
              },
            });
        },
        error: (error: unknown) => {
          this.isSaving.set(false);
          this.isCompleting.set(false);
          this.errorMessage.set(this.toErrorMessage(error));
        },
      });
  }

  protected formatTimestamp(timestamp: number) {
    return new Date(timestamp).toLocaleString();
  }

  protected getStatusBadgeClasses(status: string) {
    switch (status.trim().toUpperCase()) {
      case 'COMPLETED':
      case 'COMPLETE':
      case 'SUCCEEDED':
      case 'SUCCESS':
      case 'REVIEWED':
        return 'badge-success badge-soft';
      case 'PROCESSING':
      case 'IN PROGRESS':
      case 'RUNNING':
      case 'IN_PROGRESS':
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

  private loadReview(requestId: number, requestSetId: number, fileId: number) {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.requestDetail.set(null);

    this.titleResearchRequestsService.getById(requestId).subscribe({
      next: (requestDetail) => {
        this.requestDetail.set(requestDetail);
      },
      error: () => {
        this.requestDetail.set(null);
      },
    });

    this.titleResearchRequestsService.getFileReview(requestId, requestSetId, fileId).subscribe({
      next: (reviewModel) => {
        this.applyReview(reviewModel);
        this.isLoading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.isLoading.set(false);
      },
    });
  }

  private applyReview(reviewModel: TitleResearchFileReviewViewModel) {
    this.review.set(reviewModel);
    this.rebuildForm(reviewModel.effectiveExtraction.records);
    this.isDraftSaved.set(true);

    const firstSelection = this.findFirstBoundingBox(reviewModel.effectiveExtraction.records);
    if (firstSelection) {
      this.activeRecordIndex.set(firstSelection.recordIndex);
      this.activeFieldKey.set(firstSelection.fieldKey);
      this.viewerPage.set(firstSelection.page);
    } else {
      this.activeRecordIndex.set(null);
      this.activeFieldKey.set(null);
      this.viewerPage.set(1);
    }
  }

  private rebuildForm(records: TitleResearchRecord[]) {
    this.isInitializingForm.set(true);

    while (this.recordsArray.length > 0) {
      this.recordsArray.removeAt(0);
    }

    const boundingBoxes: TitleResearchFieldBoundingBoxes[] = [];
    for (const record of records) {
      this.recordsArray.push(this.createRecordGroup(record));
      boundingBoxes.push(record.field_bboxes ?? {});
    }

    this.recordBoundingBoxes.set(boundingBoxes);
    this.form.markAsPristine();
    this.isInitializingForm.set(false);
  }

  private createRecordGroup(record: TitleResearchRecord) {
    return new FormGroup({
      instrument: new FormControl(record.instrument ?? '', { nonNullable: true }),
      book: new FormControl(record.book ?? '', { nonNullable: true }),
      page: new FormControl(record.page ?? '', { nonNullable: true }),
      reception: new FormControl(record.reception ?? '', { nonNullable: true }),
      document_date: new FormControl(record.document_date ?? '', { nonNullable: true }),
      filing_date: new FormControl(record.filing_date ?? '', { nonNullable: true }),
      grantor: new FormControl(record.grantor ?? '', { nonNullable: true }),
      grantee: new FormControl(record.grantee ?? '', { nonNullable: true }),
      legal_description: new FormControl(record.legal_description ?? '', { nonNullable: true }),
      comments: new FormControl(record.comments ?? '', { nonNullable: true }),
    });
  }

  private buildPayload(): TitleResearchExtractionResponse {
    const reviewModel = this.review();

    return {
      schema_version: reviewModel?.effectiveExtraction.schema_version ?? null,
      parcel_id: reviewModel?.effectiveExtraction.parcel_id ?? null,
      records: this.recordsArray.controls.map((group, index) => ({
        instrument: this.normalizeValue(group.controls.instrument.value),
        book: this.normalizeValue(group.controls.book.value),
        page: this.normalizeValue(group.controls.page.value),
        reception: this.normalizeValue(group.controls.reception.value),
        document_date: this.normalizeValue(group.controls.document_date.value),
        filing_date: this.normalizeValue(group.controls.filing_date.value),
        grantor: this.normalizeValue(group.controls.grantor.value),
        grantee: this.normalizeValue(group.controls.grantee.value),
        legal_description: this.normalizeValue(group.controls.legal_description.value),
        comments: this.normalizeValue(group.controls.comments.value),
        field_bboxes: this.recordBoundingBoxes()[index] ?? {},
      })),
    };
  }

  private normalizeValue(value: string) {
    const trimmed = value.trim();
    return trimmed.length > 0 ? trimmed : null;
  }

  private findFirstBoundingBox(records: TitleResearchRecord[]) {
    for (let recordIndex = 0; recordIndex < records.length; recordIndex++) {
      const fieldBoxes = records[recordIndex].field_bboxes;
      if (!fieldBoxes) {
        continue;
      }

      for (const field of this.fieldDefinitions) {
        const box = fieldBoxes[field.key];
        if (box?.page) {
          return {
            recordIndex,
            fieldKey: field.key,
            page: box.page,
          };
        }
      }
    }

    return null;
  }

  private resolveDownloadUrl(downloadUrl: string) {
    if (/^https?:\/\//i.test(downloadUrl)) {
      return downloadUrl;
    }

    const apiUrl = environment.apiUrl.replace(/\/$/, '');
    const path = downloadUrl.startsWith('/') ? downloadUrl : `/${downloadUrl}`;
    return `${apiUrl}${path}`;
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
