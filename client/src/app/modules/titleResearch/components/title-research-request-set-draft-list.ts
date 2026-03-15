import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { FileUpload } from 'app/components/file-upload/file-upload';
import {
  FileUploadEndpointConfig,
  QueuedUploadFile,
} from 'app/components/file-upload/file-upload.models';
import { InputText } from 'app/components/input-text/input-text';
import { TitleResearchRequestSetDraft } from '../viewmodels/title-research-request';

@Component({
  selector: 'app-title-research-request-set-draft-list',
  imports: [Button, Card, FileUpload, FormsModule, InputText],
  host: {
    class: 'flex flex-col gap-2',
  },
  template: `
    <section class="rounded-xl border border-base-300 bg-base-100 px-4 py-4 shadow-sm md:px-5">
      <div class="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
        <div class="space-y-2">
          <div class="space-y-1">
            <h2 class="text-lg font-semibold text-base-content md:text-xl">
              Submit Title Research Sets
            </h2>
            <p class="max-w-2xl text-sm leading-6 text-base-content/70">
              Organize documents by request set, then submit everything together as one request.
            </p>
          </div>
        </div>
      </div>
    </section>

    <div class="flex flex-col gap-3">
      @for (requestSet of requestSets(); track requestSet.localId; let index = $index) {
        <app-card
          classes="border-base-300 bg-base-100 shadow-sm"
          bodyClasses="gap-3 p-4 md:p-5"
          [hoverable]="false">
          <div class="flex flex-col gap-3">
            <div class="flex items-start justify-between gap-4">
              <div class="space-y-1">
                <div class="flex items-center gap-2">
                  <div
                    class="badge badge-outline border-base-300 bg-base-200 px-2.5 py-1 badge-sm text-[11px] font-semibold tracking-[0.16em] text-base-content/60 uppercase">
                    Set {{ index + 1 }}
                  </div>
                  <div class="text-xs text-base-content/55">
                    {{ requestSet.files.length }} file(s)
                  </div>
                </div>
                <div class="text-sm text-base-content/65">
                  Group related parcels, legal descriptions, or exhibits together.
                </div>
              </div>
              <app-button
                text=""
                icon="delete"
                title="Remove Request Set"
                color="Ghost"
                size="Small"
                [disabled]="isSubmitting() || requestSets().length === 1"
                (click)="requestSetRemoved.emit(requestSet.localId)" />
            </div>

            <div class="grid gap-3 lg:grid-cols-[minmax(0,240px),minmax(0,1fr)] lg:items-start">
              <app-input-text
                label="Set Name"
                placeholder="Parcel A"
                inputClasses="input-sm"
                [disabled]="isSubmitting()"
                [required]="true"
                [ngModel]="requestSet.correlationKey"
                (ngModelChange)="
                  correlationKeyChanged.emit({
                    localId: requestSet.localId,
                    correlationKey: $event,
                  })
                " />

              <app-file-upload
                [endpoint]="requestSetFileUploadEndpoint()"
                [accept]="'.pdf,application/pdf'"
                [allowDirectories]="false"
                [disabled]="isSubmitting()"
                [compact]="true"
                [showUploadAction]="false"
                [browseLabel]="'Choose Files'"
                [dropLabel]="'Drop PDF files for this set'"
                [hintText]="'PDF files stay local until you submit the full request.'"
                (queueChanged)="
                  filesChanged.emit({ localId: requestSet.localId, files: $event })
                " />
            </div>
          </div>
        </app-card>
      }

      <div
        class="flex flex-col gap-3 rounded-xl border border-base-300 bg-base-100 px-4 py-3 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div class="flex flex-wrap items-center gap-2 text-sm text-base-content/70">
          <span class="font-medium text-base-content">Request sets</span>
          <span class="badge badge-outline border-base-300 bg-base-200 px-2 py-1 text-xs badge-sm">
            {{ requestSets().length }} total
          </span>
          <span class="badge badge-outline border-base-300 bg-base-200 px-2 py-1 text-xs badge-sm">
            {{ totalDraftFiles() }} file(s)
          </span>
        </div>
        <app-button
          text="Add Request Set"
          icon="add"
          color="Primary"
          classes="btn-soft"
          size="Small"
          [disabled]="isSubmitting()"
          (click)="requestSetAdded.emit()" />
      </div>
    </div>

    <div class="sticky bottom-0 z-10 mt-1">
      <div
        class="mx-auto flex w-full max-w-5xl items-center justify-between gap-3 rounded-xl border border-base-300 bg-base-100 px-4 py-3 shadow-xl">
        <app-button
          text="Reset"
          icon="restart_alt"
          color="Ghost"
          size="Small"
          [disabled]="isSubmitting()"
          (click)="draftReset.emit()" />
        <app-button
          text="Submit Request"
          icon="upload"
          color="Primary"
          size="Small"
          [loading]="isSubmitting()"
          [disabled]="!canSubmit()"
          (click)="submitRequested.emit()" />
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchRequestSetDraftList {
  /** Draft request sets to render. */
  readonly requestSets = input.required<TitleResearchRequestSetDraft[]>();

  /** Whether the draft list is in a submitting state. */
  readonly isSubmitting = input(false);

  /** Total files queued across all draft sets. */
  readonly totalDraftFiles = input(0);

  /** Local draft upload configuration. */
  readonly requestSetFileUploadEndpoint = input.required<FileUploadEndpointConfig>();

  /** Whether submission is currently valid. */
  readonly canSubmit = input(false);

  /** Emits when a new request set should be added. */
  readonly requestSetAdded = output<void>();

  /** Emits when a request set should be removed. */
  readonly requestSetRemoved = output<string>();

  /** Emits when a set name changes. */
  readonly correlationKeyChanged = output<{ correlationKey: string; localId: string }>();

  /** Emits when queued files change for a set. */
  readonly filesChanged = output<{ files: QueuedUploadFile[]; localId: string }>();

  /** Emits when the draft should be reset. */
  readonly draftReset = output<void>();

  /** Emits when submission is requested. */
  readonly submitRequested = output<void>();
}
