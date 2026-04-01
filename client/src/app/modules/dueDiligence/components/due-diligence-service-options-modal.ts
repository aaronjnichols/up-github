import { ChangeDetectionStrategy, Component, input, model, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Modal } from 'app/components/modal/modal';
import {
  DueDiligenceServiceOptionViewModel,
  DueDiligenceServiceViewModel,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

@Component({
  selector: 'app-due-diligence-service-options-modal',
  imports: [Button, DropDown, FormsModule, Modal],
  template: `
    <app-modal [(visible)]="visible" title="Service Options" width="Large">
      @if (isLoading()) {
        <div class="flex h-48 items-center justify-center">
          <span class="loading loading-lg loading-spinner"></span>
        </div>
      } @else if (!service()) {
        <div class="opacity-70">No service selected.</div>
      } @else {
        <div class="flex flex-col gap-4">
          <div class="text-sm opacity-70">{{ service()!.name }}</div>
          @if (!hasOptions()) {
            <div class="opacity-70">No options for this service.</div>
          } @else {
            <div class="grid grid-cols-1 gap-3">
              @for (opt of service()!.options; track opt.id) {
                <div
                  class="grid grid-cols-1 gap-2 rounded border border-base-300 bg-base-100 p-3 md:grid-cols-3">
                  <div class="min-w-0 md:col-span-1">
                    <div class="truncate font-medium">{{ opt.name }}</div>
                  </div>
                  <div class="md:col-span-2">
                    @if (opt.typeCode === 'Boolean') {
                      <input
                        type="checkbox"
                        class="toggle toggle-primary"
                        [checked]="isBooleanOptionEnabled(opt)"
                        (change)="onBooleanOptionChange(opt, $event)" />
                    } @else if (opt.typeCode === 'Dropdown') {
                      <app-dropdown
                        [items]="getMetadataOptions(opt)"
                        [ngModel]="getOptionValue(opt)"
                        (ngModelChange)="onDropdownChange(opt, $event)"
                        placeholder="Select an option">
                        <ng-template #selected let-item>{{ item }}</ng-template>
                        <ng-template #item let-item>{{ item }}</ng-template>
                      </app-dropdown>
                    } @else if (opt.typeCode === 'Multi-Select Dropdown') {
                      <app-dropdown
                        [items]="getMetadataOptions(opt)"
                        [multiple]="true"
                        [selectedItem]="getMultiSelectedItems(opt)"
                        (selectionChange)="onMultiSelectChange(opt, $event)"
                        placeholder="Select options...">
                        <ng-template #selected>
                          <span class="truncate">{{ getMultiSelectDisplay(opt) }}</span>
                        </ng-template>
                        <ng-template #item let-item>
                          <span class="block px-4 py-3">{{ item }}</span>
                        </ng-template>
                      </app-dropdown>
                    } @else {
                      <input
                        class="input-bordered input w-full"
                        [value]="getOptionValue(opt)"
                        (input)="onOptionValueChange(opt, $event)" />
                    }
                  </div>
                </div>
              }
            </div>
          }
        </div>
      }
      <ng-template #footer>
        <div class="flex justify-end gap-2">
          <app-button text="Close" color="Primary" classes="btn-sm" (click)="visible.set(false)" />
        </div>
      </ng-template>
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceServiceOptionsModal {
  /** Visibility of the modal */
  readonly visible = model(false);

  /** The service being configured */
  readonly service = input<DueDiligenceServiceViewModel | null>(null);

  /** Whether the options are loading */
  readonly isLoading = input(false);

  /** Current values for the options */
  readonly values = input<Record<number, string>>({});

  /** Emitted when an option value is changed */
  readonly valueChanged = output<{
    option: DueDiligenceServiceOptionViewModel;
    value: string;
  }>();

  protected hasOptions(): boolean {
    const service = this.service();
    return (service?.options?.length ?? 0) > 0;
  }

  protected getOptionValue(opt: DueDiligenceServiceOptionViewModel) {
    return this.values()[opt.id] ?? opt.defaultValue;
  }

  protected isBooleanOptionEnabled(opt: DueDiligenceServiceOptionViewModel) {
    return this.getOptionValue(opt).trim().toLowerCase() === 'true';
  }

  protected onOptionValueChange(opt: DueDiligenceServiceOptionViewModel, event: Event) {
    const input = event.target as HTMLInputElement;
    this.valueChanged.emit({ option: opt, value: input.value });
  }

  protected onBooleanOptionChange(opt: DueDiligenceServiceOptionViewModel, event: Event) {
    const checked = (event.target as HTMLInputElement).checked;
    this.valueChanged.emit({ option: opt, value: checked ? 'true' : 'false' });
  }

  protected onDropdownChange(opt: DueDiligenceServiceOptionViewModel, value: string) {
    this.valueChanged.emit({ option: opt, value });
  }

  protected onMultiSelectChange(opt: DueDiligenceServiceOptionViewModel, items: string | string[]) {
    this.valueChanged.emit({
      option: opt,
      value: JSON.stringify(Array.isArray(items) ? items : [items]),
    });
  }

  protected getMetadataOptions(opt: DueDiligenceServiceOptionViewModel): string[] {
    if (!opt.metadata) return [];
    try {
      const parsed = JSON.parse(opt.metadata);
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }

  protected getMultiSelectedItems(opt: DueDiligenceServiceOptionViewModel): string[] {
    const val = this.getOptionValue(opt);
    try {
      const parsed = JSON.parse(val);
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return val ? [val] : [];
    }
  }

  protected getMultiSelectDisplay(opt: DueDiligenceServiceOptionViewModel): string {
    const val = this.getOptionValue(opt);
    try {
      const parsed = JSON.parse(val);
      if (Array.isArray(parsed) && parsed.length > 0) {
        return parsed.join(', ');
      }
    } catch {
      if (val) return val;
    }
    return 'Select options...';
  }
}
