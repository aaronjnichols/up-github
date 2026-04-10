import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { formatTitleResearchFileSize } from '../utils/title-research-format';
import {
  getTitleResearchFileFailureSummary,
  getTitleResearchStatusBadgeClasses,
  shouldShowCompletedTitleResearchReviewStatus,
  shouldShowPendingTitleResearchReviewStatus,
  shouldShowTitleResearchReviewStatusBadge,
} from '../utils/title-research-status';
import { TitleResearchRequestFileViewModel } from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-request-file-row',
  imports: [Button, Icon],
  template: `
    <div
      class="rounded-2xl border border-base-300/80 bg-base-200/20 px-3 py-3 transition-colors hover:border-base-300 hover:bg-base-200/35">
      <div class="flex flex-col gap-2 lg:flex-row lg:items-center lg:justify-between">
        <div class="min-w-0 space-y-2">
          <a
            class="link truncate text-sm font-semibold link-primary link-hover"
            href=""
            [class.pointer-events-none]="isDownloading()"
            [class.opacity-60]="isDownloading()"
            (click)="$event.preventDefault(); fileDownloadRequested.emit(file())">
            {{ file().fileName }}
          </a>
          <div class="flex flex-wrap items-center gap-2 text-xs text-base-content/65">
            @if (file().status.trim().toUpperCase() !== 'COMPLETED') {
              <span class="badge badge-sm" [class]="getStatusBadgeClasses(file().status)">
                {{ file().status }}
              </span>
            }
            @if (file().canReview && shouldShowPendingReviewStatus(file().reviewStatus)) {
              <span
                class="rounded-full border border-warning/20 bg-warning/10 px-2.5 py-1 font-medium text-warning-content">
                Pending Review
              </span>
            } @else if (file().canReview && shouldShowCompletedReviewStatus(file().reviewStatus)) {
              <span
                class="inline-flex size-6 items-center justify-center rounded-full border border-success/25 bg-success/12 text-success"
                title="Reviewed">
                <app-icon iconCode="check_circle" />
              </span>
            } @else if (
              file().canReview && shouldShowReviewStatusBadge(file().status, file().reviewStatus)
            ) {
              <span class="rounded-full border border-base-300 bg-base-100 px-2.5 py-1 font-medium">
                {{ file().reviewStatus }}
              </span>
            }
            <span class="rounded-full border border-base-300 bg-base-100 px-2.5 py-1 font-medium">
              {{ file().fileType }}
            </span>
            <span class="rounded-full border border-base-300 bg-base-100 px-2.5 py-1 font-medium">
              {{ formatFileSize(file().fileSize) }}
            </span>
          </div>
          @if (file().status.trim().toUpperCase() === 'FAILED') {
            <div class="grid gap-1 text-xs">
              <div class="font-semibold tracking-[0.16em] text-base-content/60 uppercase">
                Issue
              </div>
              <div
                class="max-w-full overflow-x-auto rounded-xl border border-warning/25 bg-warning/10 px-2.5 py-2 [overflow-wrap:anywhere] break-words whitespace-pre-wrap text-base-content/80">
                {{ getFailureSummary() }}
              </div>
            </div>
          }
        </div>
        <div class="flex items-center justify-end gap-2">
          @if (file().canReview) {
            <app-button
              text="Review File"
              icon="edit_note"
              color="Primary"
              classes="btn-soft"
              size="Small"
              (click)="reviewRequested.emit(file().id)" />
          }
        </div>
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchRequestFileRow {
  /** File row to render. */
  readonly file = input.required<TitleResearchRequestFileViewModel>();

  /** Whether the file is currently downloading. */
  readonly isDownloading = input(false);

  /** Emits when the file should be downloaded. */
  readonly fileDownloadRequested = output<TitleResearchRequestFileViewModel>();

  /** Emits when review should open for this file. */
  readonly reviewRequested = output<number>();

  protected formatFileSize(bytes: number) {
    return formatTitleResearchFileSize(bytes);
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

  protected getFailureSummary() {
    return getTitleResearchFileFailureSummary(this.file());
  }
}
