import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import {
  getTitleResearchDisplayStatus,
  getTitleResearchStatusBadgeClasses,
} from '../utils/title-research-status';
import { TitleResearchRequestSummaryViewModel } from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-request-summary-card',
  imports: [Button, Card],
  template: `
    <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
      <div class="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
        <div class="min-w-0">
          <div class="truncate text-base font-semibold">{{ request().name }}</div>
          <div class="mt-1 flex flex-wrap items-center gap-2 text-sm opacity-70">
            <span class="badge badge-sm" [class]="statusBadgeClasses()">
              {{ displayStatus() }}
            </span>
            <span>{{ request().requestSetCount }} set(s)</span>
            <span>•</span>
            <span>{{ request().fileCount }} file(s)</span>
            @if (failedFileCount() > 0) {
              <span>•</span>
              <span>{{ failedFileCount() }} failed</span>
            }
          </div>
          <div class="text-xs opacity-60">
            Created {{ formatTimestamp(request().createdUtc) }} by {{ request().createdBy }}
          </div>
        </div>
        <app-button
          text="View Details"
          color="Primary"
          classes="btn-soft"
          size="Small"
          [loading]="isLoading()"
          [disabled]="isDisabled()"
          (click)="requestOpened.emit(request().id)" />
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchRequestSummaryCard {
  /** Request summary to render. */
  readonly request = input.required<TitleResearchRequestSummaryViewModel>();

  /** Whether the card action is in a loading state. */
  readonly isLoading = input(false);

  /** Whether the card action is disabled. */
  readonly isDisabled = input(false);

  /** Emits when the user requests the detail view. */
  readonly requestOpened = output<number>();

  protected readonly displayStatus = computed(() =>
    getTitleResearchDisplayStatus(
      this.request().status,
      this.request().completedFileCount,
      this.request().failedFileCount,
    ),
  );
  protected readonly statusBadgeClasses = computed(() =>
    getTitleResearchStatusBadgeClasses(this.displayStatus()),
  );
  protected readonly failedFileCount = computed(() => this.request().failedFileCount ?? 0);

  protected formatTimestamp(timestamp: number) {
    return new Date(timestamp).toLocaleString();
  }
}
