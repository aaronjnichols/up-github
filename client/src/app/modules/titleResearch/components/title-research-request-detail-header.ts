import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import {
  getTitleResearchDisplayStatus,
  getTitleResearchStatusBadgeClasses,
} from '../utils/title-research-status';
import { TitleResearchRequestViewModel } from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-request-detail-header',
  imports: [Button, Card],
  template: `
    <div class="flex items-center justify-between gap-3">
      <app-button
        text="Back to History"
        icon="arrow_back"
        color="Ghost"
        (click)="backRequested.emit()" />
      <app-button
        text="Refresh Detail"
        icon="refresh"
        color="Ghost"
        [loading]="isRefreshing()"
        [disabled]="isDisabled()"
        (click)="refreshRequested.emit(request().id)" />
    </div>

    <app-card
      classes="border border-base-300/80 bg-gradient-to-br from-base-100 via-base-100 to-base-200/35 shadow-sm"
      [hoverable]="false">
      <div class="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
        <div class="space-y-2">
          <div class="text-lg font-semibold tracking-tight">{{ request().name }}</div>
          <div class="flex flex-wrap items-center gap-2 text-sm text-base-content/70">
            @if (displayStatus() !== 'COMPLETED') {
              <span class="badge badge-sm" [class]="statusBadgeClasses()">
                {{ displayStatus() }}
              </span>
            }
            <span
              class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 text-xs font-medium">
              {{ request().requestSets.length }} set(s)
            </span>
            @if (failedFileCount() > 0) {
              <span
                class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 text-xs font-medium">
                {{ failedFileCount() }} failed
              </span>
            }
          </div>
        </div>
        <div class="text-xs text-base-content/55 md:text-right">
          Created {{ formattedCreatedAt() }} by {{ request().createdBy }}
        </div>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchRequestDetailHeader {
  /** Request detail model. */
  readonly request = input.required<TitleResearchRequestViewModel>();

  /** Preformatted created timestamp. */
  readonly formattedCreatedAt = input.required<string>();

  /** Whether the refresh action is loading. */
  readonly isRefreshing = input(false);

  /** Whether top actions should be disabled. */
  readonly isDisabled = input(false);

  /** Emits when the user wants to return to history. */
  readonly backRequested = output<void>();

  /** Emits when the user wants to refresh the current request. */
  readonly refreshRequested = output<number>();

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
}
