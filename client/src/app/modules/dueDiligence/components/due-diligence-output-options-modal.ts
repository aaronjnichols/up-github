import { ChangeDetectionStrategy, Component, computed, input, model, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import {
  DueDiligenceServiceOutputOptionViewModel,
  DueDiligenceServiceViewModel,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

@Component({
  selector: 'app-due-diligence-output-options-modal',
  imports: [Button, Modal],
  template: `
    <app-modal [(visible)]="visible" title="Exhibit Options" width="Large">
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
            <div class="opacity-70">No options for these exhibits.</div>
          } @else {
            <div class="grid grid-cols-1 gap-3">
              @for (out of service()!.outputs; track out.id) {
                @for (opt of out.options; track opt.id) {
                  <div
                    class="grid grid-cols-1 gap-2 rounded border border-base-300 bg-base-100 p-3 md:grid-cols-3">
                    <div class="min-w-0 md:col-span-1">
                      <div class="truncate font-medium">{{ opt.name }}</div>
                      <div class="text-xs opacity-50">{{ out.name }}</div>
                    </div>
                    <div class="md:col-span-2">
                      @if (opt.typeCode === 'Boolean') {
                        <input
                          type="checkbox"
                          class="toggle toggle-primary"
                          [checked]="isBooleanOptionEnabled(opt)"
                          (change)="onBooleanOptionChange(opt, $event)" />
                      } @else {
                        <input
                          class="input-bordered input w-full"
                          [value]="getOptionValue(opt)"
                          (input)="onOptionValueChange(opt, $event)" />
                      }
                    </div>
                  </div>
                }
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
export class DueDiligenceOutputOptionsModal {
  /** Visibility of the modal */
  readonly visible = model(false);
  /** The service whose output options are being configured */
  readonly service = input<DueDiligenceServiceViewModel | null>(null);
  /** Whether the options are loading */
  readonly isLoading = input(false);
  /** Current values for the options */
  readonly values = input<Record<number, string>>({});

  /** Emitted when an option value is changed */
  readonly valueChanged = output<{
    option: DueDiligenceServiceOutputOptionViewModel;
    value: string;
  }>();

  protected readonly hasOptions = computed(() => {
    return this.service()?.outputs?.some((o) => o.options.length) ?? false;
  });

  protected getOptionValue(opt: DueDiligenceServiceOutputOptionViewModel) {
    return this.values()[opt.id] ?? opt.defaultValue;
  }

  protected isBooleanOptionEnabled(opt: DueDiligenceServiceOutputOptionViewModel) {
    return this.getOptionValue(opt).trim().toLowerCase() === 'true';
  }

  protected onOptionValueChange(opt: DueDiligenceServiceOutputOptionViewModel, event: Event) {
    const value = (event.target as HTMLInputElement).value;
    this.valueChanged.emit({ option: opt, value });
  }

  protected onBooleanOptionChange(opt: DueDiligenceServiceOutputOptionViewModel, event: Event) {
    const checked = (event.target as HTMLInputElement).checked;
    this.valueChanged.emit({ option: opt, value: checked ? 'true' : 'false' });
  }
}
