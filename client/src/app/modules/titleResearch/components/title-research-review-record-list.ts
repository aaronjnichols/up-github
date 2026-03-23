import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormArray, ReactiveFormsModule } from '@angular/forms';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { TitleResearchReviewRecordCard } from './title-research-review-record-card';
import {
  TitleResearchFieldDefinition,
  TitleResearchFieldKey,
  TitleResearchRecordForm,
  TitleResearchRecordsForm,
} from './title-research-review.models';

@Component({
  selector: 'app-title-research-review-record-list',
  host: {
    class: 'block min-h-0 flex-1 overflow-y-auto',
  },
  imports: [Card, Icon, ReactiveFormsModule, TitleResearchReviewRecordCard],
  template: `
    @if (recordsArray().length === 0) {
      <app-card classes="bg-base-100 shadow-md shrink-0" [hoverable]="false">
        <div class="flex items-center gap-3 text-sm opacity-75">
          <app-icon iconCode="info" />
          <span
            >All extracted rows were removed. Mark the file reviewed to save these changes and
            continue.</span
          >
        </div>
      </app-card>
    } @else {
      <form class="flex flex-col gap-4 pr-1" [formGroup]="form()">
        @for (recordGroup of recordsArray().controls; track recordIndex; let recordIndex = $index) {
          <app-title-research-review-record-card
            [recordGroup]="recordGroup"
            [recordIndex]="recordIndex"
            [fieldDefinitions]="fieldDefinitions()"
            [activeFieldKey]="activeRecordIndex() === recordIndex ? activeFieldKey() : null"
            [isDisabled]="isDisabled()"
            (fieldSelected)="fieldSelected.emit($event)"
            (removeRequested)="removeRequested.emit($event)" />
        }
      </form>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchReviewRecordList {
  /** Parent form wrapping the editable record array. */
  readonly form = input.required<TitleResearchRecordsForm>();

  /** Editable record array. */
  readonly recordsArray = input.required<FormArray<TitleResearchRecordForm>>();

  /** Field definitions for each record. */
  readonly fieldDefinitions = input.required<readonly TitleResearchFieldDefinition[]>();

  /** Selected record index. */
  readonly activeRecordIndex = input<number | null>(null);

  /** Selected field key. */
  readonly activeFieldKey = input<TitleResearchFieldKey | null>(null);

  /** Whether editing actions should be disabled. */
  readonly isDisabled = input(false);

  /** Emits when a record field receives focus. */
  readonly fieldSelected = output<{ fieldKey: TitleResearchFieldKey; recordIndex: number }>();

  /** Emits when a record should be removed. */
  readonly removeRequested = output<number>();
}
