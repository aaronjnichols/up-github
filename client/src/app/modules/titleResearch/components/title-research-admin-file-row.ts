import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { formatTitleResearchFileSize } from '../utils/title-research-format';
import { isFailedTitleResearchStatus } from '../utils/title-research-status';
import { TitleResearchRequestFileViewModel } from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-admin-file-row',
  template: `
    <div class="flex items-center justify-between gap-3 rounded border border-base-300 p-3">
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
        @if (isFailedFile(file())) {
          <div class="mt-2 grid gap-1 text-xs">
            <div class="font-semibold tracking-[0.16em] text-base-content/60 uppercase">Log</div>
            <div
              class="rounded border border-error/30 bg-error/10 px-2 py-1 whitespace-pre-wrap text-base-content/80">
              {{ file().log }}
            </div>
          </div>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchAdminFileRow {
  /** Admin file detail row. */
  readonly file = input.required<TitleResearchRequestFileViewModel>();

  /** Whether the file is currently downloading. */
  readonly isDownloading = input(false);

  /** Emits when the file should be downloaded. */
  readonly fileDownloadRequested = output<TitleResearchRequestFileViewModel>();

  protected formatFileSize(bytes: number) {
    return formatTitleResearchFileSize(bytes);
  }

  protected isFailedFile(file: TitleResearchRequestFileViewModel) {
    return isFailedTitleResearchStatus(file);
  }
}
