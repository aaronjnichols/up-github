import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { formatTitleResearchFileSize } from '../utils/title-research-format';
import { isFailedTitleResearchStatus } from '../utils/title-research-status';
import { TitleResearchRequestFileViewModel } from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-admin-file-row',
  imports: [Button],
  template: `
    <div class="rounded border border-base-300 p-3">
      <div class="flex items-start justify-between gap-3">
        <div class="min-w-0">
          <a
            class="link truncate text-sm font-medium link-primary link-hover"
            href=""
            [class.pointer-events-none]="isDownloading()"
            [class.opacity-60]="isDownloading()"
            (click)="$event.preventDefault(); fileDownloadRequested.emit(file())">
            {{ file().fileName }}
          </a>
          <div class="text-xs opacity-70">
            Processing: {{ file().status }} • {{ file().fileType }} •
            {{ formatFileSize(file().fileSize) }}
          </div>
        </div>
        @if (canRetry()) {
          <app-button
            text="Retry"
            icon="refresh"
            color="Warning"
            classes="btn-soft shrink-0 self-start"
            size="Small"
            [loading]="isRetrying()"
            [disabled]="isActionDisabled()"
            (click)="fileRetryRequested.emit(file())" />
        }
      </div>
      @if (isFailedFile(file())) {
        <div class="mt-2 grid gap-1 text-xs">
          <div class="font-semibold tracking-[0.16em] text-base-content/60 uppercase">Log</div>
          <div
            class="max-w-full overflow-x-auto rounded border border-error/30 bg-error/10 px-2 py-1 [overflow-wrap:anywhere] break-words whitespace-pre-wrap text-base-content/80">
            {{ file().log }}
          </div>
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchAdminFileRow {
  /** Admin file detail row. */
  readonly file = input.required<TitleResearchRequestFileViewModel>();

  /** Whether the file is currently downloading. */
  readonly isDownloading = input(false);

  /** Whether the file is currently retrying. */
  readonly isRetrying = input(false);

  /** Whether row actions should be disabled. */
  readonly isActionDisabled = input(false);

  /** Emits when the file should be downloaded. */
  readonly fileDownloadRequested = output<TitleResearchRequestFileViewModel>();

  /** Emits when the file should be retried. */
  readonly fileRetryRequested = output<TitleResearchRequestFileViewModel>();

  protected formatFileSize(bytes: number) {
    return formatTitleResearchFileSize(bytes);
  }

  protected isFailedFile(file: TitleResearchRequestFileViewModel) {
    return isFailedTitleResearchStatus(file);
  }

  protected canRetry() {
    return this.file().status.trim().toUpperCase() === 'FAILED';
  }
}
