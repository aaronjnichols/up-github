import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { DropDown } from 'app/components/dropdown/dropdown';
import {
  DueDiligenceServiceOptionViewModel,
  DueDiligenceServiceOutputOptionViewModel,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

type DueDiligenceConfigOption =
  | DueDiligenceServiceOptionViewModel
  | DueDiligenceServiceOutputOptionViewModel;

@Component({
  selector: 'app-due-diligence-option-editor',
  imports: [DropDown],
  template: `
    <div class="rounded-[1.25rem] border border-base-300/80 bg-base-100/90 p-3 shadow-sm">
      <div class="flex items-start justify-between gap-3">
        <div class="min-w-0">
          <div class="truncate text-sm font-semibold text-base-content">{{ option().name }}</div>
        </div>
        <div
          class="rounded-full border border-base-300 bg-base-200 px-2 py-1 text-[0.65rem] font-semibold tracking-[0.18em] text-base-content/60 uppercase">
          {{ optionLabel() }}
        </div>
      </div>

      <div class="mt-3">
        @if (option().typeCode === 'Boolean') {
          <label class="flex items-center gap-3">
            <input
              type="checkbox"
              class="toggle toggle-primary"
              [checked]="resolvedValue() === 'true'"
              [disabled]="disabled()"
              (change)="onBooleanChanged($event)" />
            <span class="text-sm text-base-content/75">
              {{ resolvedValue() === 'true' ? 'Enabled' : 'Disabled' }}
            </span>
          </label>
        } @else if (option().typeCode === 'Dropdown') {
          <app-dropdown
            [items]="metadataOptions()"
            [selectedItem]="resolvedValue()"
            [disabled]="disabled()"
            placeholder="Select an option"
            (selectionChange)="valueChanged.emit($event)" />
        } @else if (option().typeCode === 'Multi-Select Dropdown') {
          <app-dropdown
            [items]="metadataOptions()"
            [disabled]="disabled()"
            [multiple]="true"
            [selectedItem]="selectedItems()"
            placeholder="Select options"
            (selectionChange)="onMultiSelectionChanged($event)">
            <ng-template #selected>
              <span class="truncate">
                {{ selectedItems().length ? selectedItems().join(', ') : 'Select options' }}
              </span>
            </ng-template>
          </app-dropdown>
        } @else if (shouldUseTextArea()) {
          <textarea
            class="textarea-bordered textarea h-24 w-full"
            [disabled]="disabled()"
            [value]="resolvedValue()"
            (input)="onTextChanged($event)"></textarea>
        } @else {
          <input
            class="input-bordered input w-full"
            [disabled]="disabled()"
            [value]="resolvedValue()"
            (input)="onTextChanged($event)" />
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceOptionEditor {
  readonly option = input.required<DueDiligenceConfigOption>();
  readonly value = input<string | null>(null);
  readonly disabled = input(false);

  readonly valueChanged = output<string>();

  protected metadataOptions() {
    const metadata = this.option().metadata;
    if (!metadata) {
      return [];
    }

    try {
      const parsed = JSON.parse(metadata);
      return Array.isArray(parsed) ? parsed.map((item) => `${item}`) : [];
    } catch {
      return [];
    }
  }

  protected onBooleanChanged(event: Event) {
    this.valueChanged.emit((event.target as HTMLInputElement).checked ? 'true' : 'false');
  }

  protected onMultiSelectionChanged(value: string | string[]) {
    const selected = Array.isArray(value) ? value : [value];
    this.valueChanged.emit(JSON.stringify(selected));
  }

  protected onTextChanged(event: Event) {
    this.valueChanged.emit((event.target as HTMLInputElement | HTMLTextAreaElement).value);
  }

  protected optionLabel() {
    switch (this.option().typeCode) {
      case 'Boolean':
        return 'On / Off';
      case 'Dropdown':
        return 'Single choice';
      case 'Multi-Select Dropdown':
        return 'Multiple choices';
      default:
        return this.shouldUseTextArea() ? 'Long text' : 'Text input';
    }
  }

  protected resolvedValue() {
    return this.value() ?? this.option().defaultValue ?? '';
  }

  protected selectedItems() {
    const value = this.resolvedValue();
    if (!value) {
      return [];
    }

    try {
      const parsed = JSON.parse(value);
      return Array.isArray(parsed) ? parsed.map((item) => `${item}`) : [];
    } catch {
      return [value];
    }
  }

  protected shouldUseTextArea() {
    return this.option().defaultValue.length > 80;
  }
}
