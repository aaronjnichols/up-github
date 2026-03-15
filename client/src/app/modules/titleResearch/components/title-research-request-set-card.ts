import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import {
  getPrimaryTitleResearchReviewFile,
  getTitleResearchStatusBadgeClasses,
  isCompletedTitleResearchStatus,
  shouldShowCompletedTitleResearchReviewStatus,
  shouldShowPendingTitleResearchReviewStatus,
  shouldShowTitleResearchReviewStatusBadge,
} from '../utils/title-research-status';
import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSetViewModel,
} from '../viewmodels/title-research-request';
import { TitleResearchRequestFileRow } from './title-research-request-file-row';

@Component({
  selector: 'app-title-research-request-set-card',
  imports: [Button, Card, Icon, TitleResearchRequestFileRow],
  template: `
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
                Set {{ setIndex() + 1 }}
              </span>
              <div class="truncate text-base font-semibold tracking-tight">
                {{ requestSet().name }}
              </div>
            </div>
            <div class="flex flex-wrap items-center gap-2 text-xs text-base-content/65">
              @if (requestSet().status.trim().toUpperCase() !== 'COMPLETED') {
                <span class="badge badge-sm" [class]="getStatusBadgeClasses(requestSet().status)">
                  {{ requestSet().status }}
                </span>
              }
              @if (
                isCompletedStatus(requestSet().status) &&
                shouldShowPendingReviewStatus(requestSet().reviewStatus)
              ) {
                <span
                  class="rounded-full border border-warning/20 bg-warning/10 px-2.5 py-1 font-medium text-warning-content">
                  Pending Review
                </span>
              } @else if (shouldShowCompletedReviewStatus(requestSet().reviewStatus)) {
                <span
                  class="inline-flex size-7 items-center justify-center rounded-full border border-success/25 bg-success/12 text-success"
                  title="Reviewed">
                  <app-icon iconCode="check_circle" />
                </span>
              } @else if (
                shouldShowReviewStatusBadge(requestSet().status, requestSet().reviewStatus)
              ) {
                <span
                  class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 font-medium">
                  {{ requestSet().reviewStatus }}
                </span>
              }
              <span
                class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 font-medium">
                {{ requestSet().files.length }} file(s)
              </span>
              @if (requestSet().reviewableFileCount > 0) {
                <span
                  class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 font-medium">
                  {{ requestSet().reviewedFileCount }}/{{ requestSet().reviewableFileCount }}
                  reviewed
                </span>
              }
            </div>
          </div>
          <div class="flex flex-wrap items-center justify-end gap-2">
            @if (primaryReviewFile(); as reviewFile) {
              <app-button
                text="Review Set"
                icon="fact_check"
                color="Primary"
                classes="btn-soft"
                size="Small"
                (click)="reviewRequested.emit(reviewFile.id)" />
            }
            @if (isCompletedStatus(requestSet().status) && requestSet().outputUrl) {
              <app-button
                text="Download Runbook"
                icon="download"
                color="Primary"
                classes="btn-soft"
                size="Small"
                [loading]="isRunbookDownloading()"
                [disabled]="isRunbookDownloading() || isRequestRunbookDownloading()"
                (click)="setRunbookRequested.emit(requestSet())" />
            }
          </div>
        </div>

        <div class="grid gap-2">
          @for (file of requestSet().files; track file.id) {
            <app-title-research-request-file-row
              [file]="file"
              [isDownloading]="downloadingFileIds().includes(file.id)"
              (fileDownloadRequested)="fileDownloadRequested.emit($event)"
              (reviewRequested)="reviewRequested.emit($event)" />
          }
        </div>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchRequestSetCard {
  /** Request set detail to render. */
  readonly requestSet = input.required<TitleResearchRequestSetViewModel>();

  /** Zero-based request set index. */
  readonly setIndex = input.required<number>();

  /** Downloading file ids for the current request. */
  readonly downloadingFileIds = input<number[]>([]);

  /** Whether this set runbook is downloading. */
  readonly isRunbookDownloading = input(false);

  /** Whether another request runbook download is active. */
  readonly isRequestRunbookDownloading = input(false);

  /** Emits when a review route should open. */
  readonly reviewRequested = output<number>();

  /** Emits when a file download should start. */
  readonly fileDownloadRequested = output<TitleResearchRequestFileViewModel>();

  /** Emits when a set runbook download should start. */
  readonly setRunbookRequested = output<TitleResearchRequestSetViewModel>();

  protected primaryReviewFile() {
    return getPrimaryTitleResearchReviewFile(this.requestSet());
  }

  protected getStatusBadgeClasses(status: string) {
    return getTitleResearchStatusBadgeClasses(status);
  }

  protected shouldShowReviewStatusBadge(status: string, reviewStatus: string) {
    return shouldShowTitleResearchReviewStatusBadge(status, reviewStatus);
  }

  protected shouldShowPendingReviewStatus(reviewStatus: string) {
    return shouldShowPendingTitleResearchReviewStatus(reviewStatus);
  }

  protected shouldShowCompletedReviewStatus(reviewStatus: string) {
    return shouldShowCompletedTitleResearchReviewStatus(reviewStatus);
  }

  protected isCompletedStatus(status: string) {
    return isCompletedTitleResearchStatus(status);
  }
}
