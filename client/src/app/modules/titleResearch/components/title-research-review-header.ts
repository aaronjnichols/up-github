import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Card } from 'app/components/card/card';
import { formatTitleResearchTimestamp } from '../utils/title-research-format';
import {
  getTitleResearchStatusBadgeClasses,
  shouldShowTitleResearchReviewStatusBadge,
} from '../utils/title-research-status';
import { TitleResearchFileReviewViewModel } from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-review-header',
  imports: [Card],
  template: `
    <app-card classes="bg-base-100 shadow-md shrink-0" [hoverable]="false">
      <div class="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
        <div class="space-y-1">
          <div class="text-lg font-semibold">{{ review().file.fileName }}</div>
          <div class="flex flex-wrap items-center gap-2 text-sm opacity-70">
            <span class="badge badge-sm" [class]="getStatusBadgeClasses(review().file.status)">
              {{ review().file.status }}
            </span>
            @if (shouldShowReviewStatusBadge(review().file.status, review().file.reviewStatus)) {
              <span
                class="badge badge-sm"
                [class]="getStatusBadgeClasses(review().file.reviewStatus)">
                {{ review().file.reviewStatus }}
              </span>
            }
            <span>{{ review().requestSet.name }}</span>
          </div>
        </div>
        <div class="text-right text-xs opacity-60">
          <div>
            Reviewed {{ review().requestSet.reviewedFileCount }} of
            {{ review().requestSet.reviewableFileCount }} file(s)
          </div>
          @if (review().file.reviewedUtc) {
            <div>Last reviewed {{ formattedReviewedAt() }}</div>
          }
        </div>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchReviewHeader {
  /** File review model. */
  readonly review = input.required<TitleResearchFileReviewViewModel>();

  /** Emits when the user returns to the request detail page. */
  readonly backRequested = output<void>();

  /** Emits when the user saves a review draft. */
  readonly saveRequested = output<void>();

  /** Emits when the user marks the file reviewed. */
  readonly markReviewedRequested = output<void>();

  protected formattedReviewedAt() {
    const reviewedUtc = this.review().file.reviewedUtc;
    return reviewedUtc === null || reviewedUtc === undefined
      ? ''
      : formatTitleResearchTimestamp(reviewedUtc);
  }

  protected getStatusBadgeClasses(status: string) {
    return getTitleResearchStatusBadgeClasses(status);
  }

  protected shouldShowReviewStatusBadge(status: string, reviewStatus: string) {
    return shouldShowTitleResearchReviewStatusBadge(status, reviewStatus);
  }
}
