import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';

@Component({
  selector: 'app-title-research-request-runbook-card',
  imports: [Button, Card],
  template: `
    <app-card
      classes="overflow-hidden border border-primary/20 bg-base-100 shadow-md"
      bodyClasses="gap-3 p-4 md:p-5"
      [hoverable]="false">
      <div class="flex flex-col gap-4">
        <div class="space-y-1">
          <div class="text-xs font-semibold tracking-[0.22em] text-primary uppercase">
            Request Export
          </div>
          <div class="text-lg font-semibold tracking-tight text-base-content">
            Download the full request runbook
          </div>
          <div class="max-w-2xl text-sm leading-6 text-base-content/70">
            Export one workbook with the reviewed data from every file across every set in this
            request.
          </div>
        </div>
        <div class="flex justify-start">
          <app-button
            text="Download Full Runbook"
            icon="download"
            color="Primary"
            classes="btn-wide shadow-sm"
            [loading]="isDownloading()"
            [disabled]="isDisabled()"
            (click)="runbookRequested.emit()" />
        </div>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchRequestRunbookCard {
  /** Whether the request runbook is downloading. */
  readonly isDownloading = input(false);

  /** Whether the download action should be disabled. */
  readonly isDisabled = input(false);

  /** Emits when the full request runbook should download. */
  readonly runbookRequested = output<void>();
}
