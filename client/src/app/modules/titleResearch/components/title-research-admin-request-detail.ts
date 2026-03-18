import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { formatTitleResearchTimestamp } from '../utils/title-research-format';
import { canRetryTitleResearchRequest } from '../utils/title-research-status';
import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';
import { TitleResearchAdminRequestSetCard } from './title-research-admin-request-set-card';

@Component({
  selector: 'app-title-research-admin-request-detail',
  imports: [Button, Card, TitleResearchAdminRequestSetCard],
  template: `
    <div class="flex flex-col gap-6">
      <div class="flex items-center justify-between gap-3">
        <app-button
          text="Back to Queue"
          icon="arrow_back"
          color="Ghost"
          (click)="backRequested.emit()" />
        <div class="flex items-center gap-2">
          @if (canRetry()) {
            <app-button
              text="Retry"
              icon="refresh"
              color="Warning"
              classes="btn-soft"
              [loading]="isRetrying()"
              [disabled]="isActionsDisabled()"
              (click)="retryRequested.emit(request().id)" />
          }
          <app-button
            text="Refresh Detail"
            icon="refresh"
            color="Ghost"
            [loading]="isRefreshing()"
            [disabled]="isActionsDisabled()"
            (click)="refreshRequested.emit(request().id)" />
        </div>
      </div>

      <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
        <div class="flex flex-col gap-2">
          <div class="text-lg font-semibold">{{ request().name }}</div>
          <div class="text-sm opacity-70">
            {{ request().status }} • {{ request().requestSets.length }} set(s)
          </div>
          <div class="text-xs opacity-60">
            Created {{ formattedCreatedAt() }} by {{ request().createdBy }}
          </div>
        </div>
      </app-card>

      <div class="grid grid-cols-1 gap-4">
        @for (requestSet of request().requestSets; track requestSet.id; let setIndex = $index) {
          <app-title-research-admin-request-set-card
            [requestSet]="requestSet"
            [setIndex]="setIndex"
            [downloadingFileIds]="downloadingFileIds()"
            [retryingFileId]="retryingFileId()"
            [isActionsDisabled]="isActionsDisabled()"
            (fileDownloadRequested)="fileDownloadRequested.emit($event)"
            (fileRetryRequested)="fileRetryRequested.emit($event)" />
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchAdminRequestDetail {
  /** Selected admin request detail model. */
  readonly request = input.required<TitleResearchRequestViewModel>();

  /** Downloading file ids for the current request. */
  readonly downloadingFileIds = input<number[]>([]);

  /** Whether refresh is loading. */
  readonly isRefreshing = input(false);

  /** Whether retry is loading. */
  readonly isRetrying = input(false);

  /** File id currently being retried. */
  readonly retryingFileId = input<number | null>(null);

  /** Whether actions should be disabled. */
  readonly isActionsDisabled = input(false);

  /** Emits when the user returns to the queue. */
  readonly backRequested = output<void>();

  /** Emits when the request should refresh. */
  readonly refreshRequested = output<number>();

  /** Emits when the request should retry. */
  readonly retryRequested = output<number>();

  /** Emits when a file download should start. */
  readonly fileDownloadRequested = output<TitleResearchRequestFileViewModel>();

  /** Emits when a file retry should start. */
  readonly fileRetryRequested = output<TitleResearchRequestFileViewModel>();

  protected formattedCreatedAt() {
    return formatTitleResearchTimestamp(this.request().createdUtc);
  }

  protected canRetry() {
    if (this.request().status.trim().toUpperCase() === 'FAILED') {
      return true;
    }
    return canRetryTitleResearchRequest(this.request().requestSets);
  }
}
