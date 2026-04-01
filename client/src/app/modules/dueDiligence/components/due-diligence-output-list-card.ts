import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { DueDiligenceServiceOutputViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

export type DueDiligenceOutputRow = DueDiligenceServiceOutputViewModel & {
  serviceName: string;
  optionCount: number;
};

@Component({
  selector: 'app-due-diligence-output-list-card',
  imports: [Icon],
  template: `
    <div class="flex flex-col gap-2">
      @if (isLoading()) {
        <div class="flex items-center gap-3 py-2 opacity-70">
          <span class="loading loading-sm loading-spinner"></span>
          <span class="text-sm">Loading exhibits…</span>
        </div>
      } @else {
        @for (output of outputs(); track output.id) {
          <div
            class="flex items-center justify-between gap-3 rounded-box border border-base-300 bg-base-100 px-3 py-2">
            <div class="flex min-w-0 items-center gap-3">
              <input
                type="checkbox"
                class="toggle toggle-primary toggle-sm"
                [checked]="selectedOutputIds().has(output.id)"
                [disabled]="!selectedServiceIds().has(output.serviceId)"
                (change)="onToggleOutput(output.id)" />

              <div class="min-w-0">
                <div class="truncate text-sm">{{ output.name }}</div>
                <div class="truncate text-xs opacity-60">{{ output.serviceName }}</div>
              </div>
            </div>

            @if (output.optionCount) {
              <button
                type="button"
                class="btn btn-ghost btn-circle btn-xs"
                aria-label="Configure exhibit options"
                title="Options"
                (click)="onOpenOptions(output.serviceId)">
                <app-icon iconCode="settings" class="text-base opacity-60" />
              </button>
            }
          </div>
        }

        @if (!outputs().length) {
          <div class="py-2 text-sm opacity-70">No exhibits found.</div>
        }
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceOutputListCard {
  /** List of available outputs */
  readonly outputs = input.required<DueDiligenceOutputRow[]>();

  /** Set of selected output IDs */
  readonly selectedOutputIds = input.required<Set<number>>();

  /** Set of selected service IDs - used to validate dependencies */
  readonly selectedServiceIds = input.required<Set<number>>();

  /** Whether the outputs are loading */
  readonly isLoading = input(false);

  /** Emitted when an output is toggled */
  readonly outputToggled = output<number>();

  /** Emitted when the options for an output's service are requested */
  readonly optionsOpened = output<number>();

  protected onToggleOutput(id: number) {
    this.outputToggled.emit(id);
  }

  protected onOpenOptions(serviceId: number) {
    this.optionsOpened.emit(serviceId);
  }
}
