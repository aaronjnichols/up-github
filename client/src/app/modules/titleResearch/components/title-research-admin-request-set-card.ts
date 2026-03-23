import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Card } from 'app/components/card/card';
import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSetViewModel,
} from '../viewmodels/title-research-request';
import { TitleResearchAdminFileRow } from './title-research-admin-file-row';

@Component({
  selector: 'app-title-research-admin-request-set-card',
  imports: [Card, TitleResearchAdminFileRow],
  template: `
    <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
      <div class="flex flex-col gap-3">
        <div class="text-base font-semibold">Set {{ setIndex() + 1 }}: {{ requestSet().name }}</div>
        <div class="text-sm opacity-70">
          {{ requestSet().status }} • {{ requestSet().files.length }} file(s)
        </div>

        <div class="flex flex-col gap-2">
          @for (file of requestSet().files; track file.id) {
            <app-title-research-admin-file-row
              [file]="file"
              [isDownloading]="downloadingFileIds().includes(file.id)"
              [isRetrying]="retryingFileId() === file.id"
              [isActionDisabled]="isActionsDisabled()"
              (fileDownloadRequested)="fileDownloadRequested.emit($event)"
              (fileRetryRequested)="fileRetryRequested.emit($event)" />
          }
        </div>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchAdminRequestSetCard {
  /** Request set detail for the admin queue. */
  readonly requestSet = input.required<TitleResearchRequestSetViewModel>();

  /** Zero-based index of this request set. */
  readonly setIndex = input.required<number>();

  /** Downloading file ids for the selected request. */
  readonly downloadingFileIds = input<number[]>([]);

  /** File id currently being retried. */
  readonly retryingFileId = input<number | null>(null);

  /** Whether set actions should be disabled. */
  readonly isActionsDisabled = input(false);

  /** Emits when an admin file download should start. */
  readonly fileDownloadRequested = output<TitleResearchRequestFileViewModel>();

  /** Emits when an admin file retry should start. */
  readonly fileRetryRequested = output<TitleResearchRequestFileViewModel>();
}
