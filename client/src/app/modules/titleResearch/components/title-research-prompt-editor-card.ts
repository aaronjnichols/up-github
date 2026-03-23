import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { TextArea } from 'app/components/textarea/textarea';
import { formatTitleResearchTimestamp } from '../utils/title-research-format';
import { TitleResearchPromptViewModel } from '../viewmodels/title-research-prompt';

export type TitleResearchPromptEditor = TitleResearchPromptViewModel & {
  draftPrompt: string;
};

@Component({
  selector: 'app-title-research-prompt-editor-card',
  imports: [Button, Card, FormsModule, TextArea],
  template: `
    <app-card classes="bg-base-100 shadow-md" [hoverable]="false">
      <div class="flex flex-col gap-4">
        <div class="flex flex-col gap-2 md:flex-row md:items-start md:justify-between">
          <div class="space-y-1">
            <div class="text-base font-semibold">{{ prompt().promptType }}</div>
            @if (prompt().id !== null && prompt().modifiedUtc !== null && prompt().modifiedBy) {
              <div class="text-xs opacity-60">
                Latest saved {{ formatTimestamp(prompt().modifiedUtc) }} by
                {{ prompt().modifiedBy }}
              </div>
            } @else {
              <div class="text-xs opacity-60">No saved prompt yet for this type.</div>
            }
          </div>
          <app-button
            text="Update Prompt"
            icon="save"
            color="Primary"
            classes="btn-soft"
            size="Small"
            [loading]="isSaving()"
            [disabled]="!canSave()"
            (click)="saveRequested.emit(prompt().promptType)" />
        </div>

        <app-textarea
          label="Prompt"
          [rows]="10"
          [ngModel]="prompt().draftPrompt"
          [disabled]="isSaving()"
          (ngModelChange)="
            draftChanged.emit({ draftPrompt: $event, promptType: prompt().promptType })
          " />
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TitleResearchPromptEditorCard {
  /** Prompt editor state for one prompt type. */
  readonly prompt = input.required<TitleResearchPromptEditor>();

  /** Whether this prompt is currently saving. */
  readonly isSaving = input(false);

  /** Whether the prompt can be saved. */
  readonly canSave = input(false);

  /** Emits when the prompt draft changes. */
  readonly draftChanged = output<{ draftPrompt: string; promptType: string }>();

  /** Emits when the prompt should be saved. */
  readonly saveRequested = output<string>();

  protected formatTimestamp(timestamp: number | null) {
    return timestamp === null ? '' : formatTitleResearchTimestamp(timestamp);
  }
}
