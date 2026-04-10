import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import {
  getPrimaryTitleResearchReviewFile,
  getTitleResearchDisplayStatus,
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

type TitleResearchRequestSetFileFilter = 'all' | 'failed' | 'inProgress' | 'pendingReview';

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
              @if (displayStatus() !== 'COMPLETED') {
                <span class="badge badge-sm" [class]="statusBadgeClasses()">
                  {{ displayStatus() }}
                </span>
              }
              @if (
                isCompletedLikeStatus() && shouldShowPendingReviewStatus(requestSet().reviewStatus)
              ) {
                <span
                  class="rounded-full border border-warning/20 bg-warning/10 px-2.5 py-1 font-medium text-warning-content">
                  Pending Review
                </span>
              } @else if (
                isCompletedLikeStatus() &&
                shouldShowCompletedReviewStatus(requestSet().reviewStatus)
              ) {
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
              @if (failedFileCount() > 0) {
                <span
                  class="rounded-full border border-base-300 bg-base-200/70 px-2.5 py-1 font-medium">
                  {{ failedFileCount() }} failed
                </span>
              }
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
            <div class="dropdown dropdown-end">
              <button
                #filterTrigger
                tabindex="0"
                type="button"
                title="Filter files"
                class="btn border border-base-300/80 bg-base-100/90 px-3 text-xs font-semibold tracking-[0.14em] text-base-content/70 uppercase btn-ghost btn-sm hover:border-base-300 hover:bg-base-200/70 hover:text-base-content">
                <app-icon iconCode="filter_list" />
                {{ activeFilterLabel() }}
              </button>
              <ul
                tabindex="0"
                class="dropdown-content menu z-20 mt-1 w-52 rounded-xl border border-base-300/80 bg-base-100 p-1.5 shadow-xl">
                @for (option of filterOptions(); track option.value) {
                  <li>
                    <button
                      type="button"
                      class="flex w-full items-center justify-between gap-3 rounded-lg px-3 py-2 text-sm font-medium"
                      [class.bg-base-200/80]="activeFilter() === option.value"
                      (click)="selectFilter(option.value, filterTrigger, $event)">
                      <span>{{ option.label }}</span>
                      @if (option.count > 0) {
                        <span
                          class="rounded-full border border-base-300 bg-base-100 px-2 py-0.5 text-[11px] font-semibold text-base-content/60">
                          {{ option.count }}
                        </span>
                      }
                    </button>
                  </li>
                }
              </ul>
            </div>
            @if (primaryReviewFile(); as reviewFile) {
              <app-button
                text="Review Set"
                icon="fact_check"
                color="Primary"
                classes="btn-soft"
                size="Small"
                (click)="reviewRequested.emit(reviewFile.id)" />
            }
            @if (requestSet().outputUrl) {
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

        @if (activeFilter() !== 'all') {
          <div
            class="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-base-300/80 bg-base-200/30 px-3 py-2 text-xs text-base-content/65">
            <span
              >{{ filteredFiles().length }} of {{ requestSet().files.length }} file(s) shown</span
            >
            <button
              type="button"
              class="font-semibold tracking-[0.14em] text-primary uppercase"
              (click)="activeFilter.set('all')">
              Clear Filter
            </button>
          </div>
        }

        <div class="grid gap-2">
          @if (filteredFiles().length === 0) {
            <div
              class="rounded-2xl border border-dashed border-base-300/80 bg-base-200/15 px-4 py-6 text-center text-sm text-base-content/60">
              No files match this filter.
            </div>
          } @else {
            @for (file of filteredFiles(); track file.id) {
              <app-title-research-request-file-row
                [file]="file"
                [isDownloading]="downloadingFileIds().includes(file.id)"
                (fileDownloadRequested)="fileDownloadRequested.emit($event)"
                (reviewRequested)="reviewRequested.emit($event)" />
            }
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

  protected readonly activeFilter = signal<TitleResearchRequestSetFileFilter>('all');
  protected readonly displayStatus = computed(() =>
    getTitleResearchDisplayStatus(
      this.requestSet().status,
      this.requestSet().completedFileCount,
      this.requestSet().failedFileCount,
    ),
  );
  protected readonly statusBadgeClasses = computed(() =>
    getTitleResearchStatusBadgeClasses(this.displayStatus()),
  );
  protected readonly failedFileCount = computed(() => this.requestSet().failedFileCount ?? 0);
  protected readonly filteredFiles = computed(() =>
    this.requestSet().files.filter((file) => this.matchesActiveFilter(file)),
  );
  protected readonly activeFilterLabel = computed(
    () =>
      this.filterOptions().find((option) => option.value === this.activeFilter())?.label ??
      'All Files',
  );
  protected readonly filterOptions = computed(() => [
    { value: 'all' as const, label: 'All Files', count: this.requestSet().files.length },
    {
      value: 'failed' as const,
      label: 'Failed',
      count: this.requestSet().files.filter((file) => this.matchesFailedFilter(file)).length,
    },
    {
      value: 'inProgress' as const,
      label: 'In Progress',
      count: this.requestSet().files.filter((file) => this.matchesInProgressFilter(file)).length,
    },
    {
      value: 'pendingReview' as const,
      label: 'Pending Review',
      count: this.requestSet().files.filter((file) => this.matchesPendingReviewFilter(file)).length,
    },
  ]);

  protected primaryReviewFile() {
    return getPrimaryTitleResearchReviewFile(this.requestSet());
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

  protected isCompletedLikeStatus() {
    return isCompletedTitleResearchStatus(
      this.requestSet().status,
      this.requestSet().completedFileCount,
      this.requestSet().failedFileCount,
    );
  }

  protected isCompletedStatus(
    status: string,
    completedFileCount?: number,
    failedFileCount?: number,
  ) {
    return isCompletedTitleResearchStatus(status, completedFileCount, failedFileCount);
  }

  protected matchesActiveFilter(file: TitleResearchRequestFileViewModel) {
    switch (this.activeFilter()) {
      case 'failed':
        return this.matchesFailedFilter(file);
      case 'inProgress':
        return this.matchesInProgressFilter(file);
      case 'pendingReview':
        return this.matchesPendingReviewFilter(file);
      default:
        return true;
    }
  }

  private matchesFailedFilter(file: TitleResearchRequestFileViewModel) {
    return file.status.trim().toUpperCase() === 'FAILED';
  }

  private matchesInProgressFilter(file: TitleResearchRequestFileViewModel) {
    const normalizedStatus = file.status.trim().toUpperCase();
    const normalizedReviewStatus = file.reviewStatus.trim().toUpperCase();
    return (
      normalizedStatus === 'PROCESSING' ||
      normalizedStatus === 'IN_PROGRESS' ||
      normalizedReviewStatus === 'IN_PROGRESS'
    );
  }

  private matchesPendingReviewFilter(file: TitleResearchRequestFileViewModel) {
    return file.canReview && this.shouldShowPendingReviewStatus(file.reviewStatus);
  }

  protected selectFilter(
    filter: TitleResearchRequestSetFileFilter,
    filterTrigger: HTMLButtonElement,
    event: MouseEvent,
  ) {
    this.activeFilter.set(filter);
    queueMicrotask(() => {
      filterTrigger.blur();
      if (event.currentTarget instanceof HTMLButtonElement) {
        event.currentTarget.blur();
      }
      if (document.activeElement instanceof HTMLElement) {
        document.activeElement.blur();
      }
    });
  }
}
