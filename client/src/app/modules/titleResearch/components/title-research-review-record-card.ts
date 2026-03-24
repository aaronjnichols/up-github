import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { InputText } from 'app/components/input-text/input-text';
import { TextArea } from 'app/components/textarea/textarea';
import {
  TitleResearchFieldDefinition,
  TitleResearchFieldKey,
  TitleResearchRecordForm,
} from './title-research-review.models';

@Component({
  selector: 'app-title-research-review-record-card',
  imports: [Button, Card, InputText, ReactiveFormsModule, TextArea],
  template: `
    <app-card classes="bg-base-100 shadow-md shrink-0" [hoverable]="false">
      <div class="flex flex-col gap-4">
        <div class="flex items-center justify-between gap-3">
          <div class="text-base font-semibold">Record {{ recordIndex() + 1 }}</div>
          <app-button
            text="Remove Row"
            icon="delete"
            color="Ghost"
            size="Small"
            [disabled]="isDisabled()"
            (click)="removeRequested.emit(recordIndex())" />
        </div>

        <div class="flex flex-col gap-3">
          @for (field of fieldDefinitions(); track field.key) {
            <div
              class="rounded-xl border border-base-300 p-3 transition-colors"
              [class.border-primary]="activeFieldKey() === field.key"
              (focusin)="fieldSelected.emit({ fieldKey: field.key, recordIndex: recordIndex() })">
              @if (field.multiline) {
                <app-textarea
                  [label]="field.label"
                  [rows]="field.rows ?? 4"
                  [formControl]="recordGroup().controls[field.key]"
                  [placeholder]="field.placeholder ?? ''" />
              } @else {
                <app-input-text
                  [label]="field.label"
                  [formControl]="recordGroup().controls[field.key]"
                  [placeholder]="field.placeholder ?? ''"
                  [autofocus]="recordIndex() === 0 && field.key === 'instrument'" />
              }
            </div>
          }
        </div>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchReviewRecordCard {
  /** One editable extracted record. */
  readonly recordGroup = input.required<TitleResearchRecordForm>();

  /** Zero-based record index. */
  readonly recordIndex = input.required<number>();

  /** Available fields to render. */
  readonly fieldDefinitions = input.required<readonly TitleResearchFieldDefinition[]>();

  /** Currently selected field for this record. */
  readonly activeFieldKey = input<TitleResearchFieldKey | null>(null);

  /** Whether record actions are disabled. */
  readonly isDisabled = input(false);

  /** Emits when a field receives focus. */
  readonly fieldSelected = output<{ fieldKey: TitleResearchFieldKey; recordIndex: number }>();

  /** Emits when the record should be removed. */
  readonly removeRequested = output<number>();
}
