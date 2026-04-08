import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { PdfViewerBoundingBox } from 'app/components/pdf-viewer/pdf-viewer';
import { ToastService } from 'app/components/toast/toast.service';
import { environment } from 'environments/environment';
import { TitleResearchNavBar } from '../components/title-research-nav-bar';
import { TitleResearchReviewHeader } from '../components/title-research-review-header';
import { TitleResearchReviewPdfPanel } from '../components/title-research-review-pdf-panel';
import { TitleResearchReviewRecordList } from '../components/title-research-review-record-list';
import { normalizeTitleResearchRecordDate } from '../utils/title-research-format';
import {
  createTitleResearchRecordGroup,
  titleResearchFieldDefinitions,
  TitleResearchFieldKey,
  TitleResearchRecordForm,
  TitleResearchRecordsForm,
} from '../components/title-research-review.models';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import {
  TitleResearchExtractionResponse,
  TitleResearchFieldBoundingBoxes,
  TitleResearchFileReviewViewModel,
  TitleResearchRecord,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';

type TitleResearchReviewTarget = {
  requestId: number;
  requestSetId: number;
  fileId: number;
};

@Component({
  selector: 'app-title-research-review',
  imports: [
    Button,
    Icon,
    PageComponent,
    ReactiveFormsModule,
    TitleResearchNavBar,
    TitleResearchReviewHeader,
    TitleResearchReviewPdfPanel,
    TitleResearchReviewRecordList,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-title-research-nav-bar [isAdmin]="false" />
      </ng-template>

      <div
        class="mx-auto grid h-full min-h-0 w-full grid-rows-[1fr] gap-4 overflow-hidden p-4 md:p-6">
        @if (isLoading()) {
          <div class="flex justify-center p-10 text-center">
            <span class="loading loading-lg loading-spinner"></span>
          </div>
        } @else if (review(); as reviewModel) {
          <div
            class="grid h-full min-h-0 min-w-0 grid-cols-1 gap-4 xl:grid-cols-[minmax(0,500px)_minmax(0,1fr)]">
            <div class="flex h-full min-h-0 flex-col gap-4 overflow-hidden xl:max-w-[500px]">
              <app-title-research-review-header class="shrink-0" [review]="reviewModel" />

              <app-title-research-review-record-list
                class="min-h-0 flex-1 overflow-y-auto"
                [form]="form"
                [recordsArray]="recordsArray"
                [fieldDefinitions]="fieldDefinitions"
                [activeRecordIndex]="activeRecordIndex()"
                [activeFieldKey]="activeFieldKey()"
                [isDisabled]="isSaving() || isCompleting()"
                (fieldSelected)="selectField($event.recordIndex, $event.fieldKey)"
                (removeRequested)="removeRecord($event)" />

              <div
                class="flex shrink-0 flex-wrap items-center justify-between gap-2 border-t border-base-200 pt-2">
                <app-button
                  text="Back to Request"
                  icon="arrow_back"
                  color="Ghost"
                  [disabled]="isSaving() || isCompleting()"
                  (click)="goBackToRequest()" />
                <div class="flex shrink-0 flex-wrap items-center justify-end gap-2">
                  <app-button
                    text="Save Draft"
                    icon="save"
                    color="Secondary"
                    classes="btn-soft"
                    [loading]="isSaving()"
                    [disabled]="!canSave() || isDraftSaved()"
                    (click)="save()" />
                  <app-button
                    [text]="markReviewedButtonText()"
                    icon="task_alt"
                    color="Primary"
                    [loading]="isCompleting()"
                    [disabled]="!canMarkReviewed()"
                    (click)="markReviewed()" />
                </div>
              </div>
            </div>

            <app-title-research-review-pdf-panel
              class="min-h-0"
              [pdfUrl]="pdfUrl()"
              [viewerPage]="viewerPage()"
              [selectedBoundingBox]="selectedBoundingBox()"
              [isDraftSaved]="isDraftSaved()" />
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

  protected readonly form: TitleResearchRecordsForm = new FormGroup({
    records: new FormArray<TitleResearchRecordForm>([]),
  });
  protected readonly fieldDefinitions = titleResearchFieldDefinitions;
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
    if (!box || !this.isBoundingBoxValid(box)) {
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
      this.recordsArray.push(createTitleResearchRecordGroup(record));
      boundingBoxes.push(record.field_bboxes ?? {});
    }

    this.recordBoundingBoxes.set(boundingBoxes);
    this.form.markAsPristine();
    this.isInitializingForm.set(false);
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
        document_date: this.normalizeDateValue(group.controls.document_date.value),
        filing_date: this.normalizeDateValue(group.controls.filing_date.value),
        grantor: this.normalizeValue(group.controls.grantor.value),
        grantee: this.normalizeValue(group.controls.grantee.value),
        legal_description: this.normalizeValue(group.controls.legal_description.value),
        comments: this.normalizeValue(group.controls.comments.value),
        field_bboxes: this.normalizeFieldBoundingBoxes(this.recordBoundingBoxes()[index]),
      })),
    };
  }

  private normalizeValue(value: string) {
    const trimmed = value.trim();
    return trimmed.length > 0 ? trimmed : null;
  }

  private normalizeDateValue(value: string) {
    const normalized = this.normalizeValue(value);
    return normalized === null ? null : normalizeTitleResearchRecordDate(normalized);
  }

  private isBoundingBoxValid(box: PdfViewerBoundingBox) {
    if (
      !this.isNormalizedValue(box.x) ||
      !this.isNormalizedValue(box.y) ||
      !this.isNormalizedValue(box.width) ||
      !this.isNormalizedValue(box.height)
    ) {
      return false;
    }

    const hasCornerBox =
      box.x1 !== null &&
      box.x1 !== undefined &&
      box.y1 !== null &&
      box.y1 !== undefined &&
      box.x2 !== null &&
      box.x2 !== undefined &&
      box.y2 !== null &&
      box.y2 !== undefined;

    if (!hasCornerBox) {
      return true;
    }

    const x1 = box.x1!;
    const y1 = box.y1!;
    const x2 = box.x2!;
    const y2 = box.y2!;

    return (
      this.isNormalizedValue(x1) &&
      this.isNormalizedValue(y1) &&
      this.isNormalizedValue(x2) &&
      this.isNormalizedValue(y2)
    );
  }

  private isNormalizedValue(value: number) {
    return value >= 0 && value <= 1;
  }

  private normalizeFieldBoundingBoxes(fieldBoundingBoxes?: TitleResearchFieldBoundingBoxes | null) {
    if (!fieldBoundingBoxes) {
      return {};
    }

    return Object.fromEntries(
      Object.entries(fieldBoundingBoxes).map(([field, box]) => [
        field,
        box ? this.normalizeBoundingBox(box) : null,
      ]),
    ) as TitleResearchFieldBoundingBoxes;
  }

  private normalizeBoundingBox(box: PdfViewerBoundingBox): PdfViewerBoundingBox {
    return {
      page: box.page,
      x: this.clampNormalizedValue(box.x),
      y: this.clampNormalizedValue(box.y),
      width: this.clampNormalizedValue(box.width),
      height: this.clampNormalizedValue(box.height),
      x1:
        box.x1 === null || box.x1 === undefined ? box.x1 : this.clampNormalizedValue(box.x1),
      y1:
        box.y1 === null || box.y1 === undefined ? box.y1 : this.clampNormalizedValue(box.y1),
      x2:
        box.x2 === null || box.x2 === undefined ? box.x2 : this.clampNormalizedValue(box.x2),
      y2:
        box.y2 === null || box.y2 === undefined ? box.y2 : this.clampNormalizedValue(box.y2),
    };
  }

  private clampNormalizedValue(value: number) {
    return Math.min(1, Math.max(0, value));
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
