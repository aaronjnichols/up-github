import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DueDiligenceServiceOutputViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

export type DueDiligenceOutputRow = DueDiligenceServiceOutputViewModel & {
  serviceName: string;
  optionCount: number;
};

@Component({
  selector: 'app-due-diligence-output-list-card',
  imports: [Button, Card],
  template: `
    <app-card title="Map Exhibits">
      <div class="flex flex-col gap-3">
        @if (isLoading()) {
          <div class="flex items-center gap-3 opacity-70">
            <span class="loading loading-sm loading-spinner"></span>
            <span>Loading exhibits…</span>
          </div>
        } @else {
          @for (output of outputs(); track output.id) {
            <div
              class="flex items-center justify-between gap-3 rounded border border-base-300 bg-base-100 p-3">
              <div class="flex min-w-0 items-center gap-3">
                <input
                  type="checkbox"
                  class="toggle toggle-error"
                  [checked]="selectedOutputIds().has(output.id)"
                  [disabled]="!selectedServiceIds().has(output.serviceId)"
                  (change)="onToggleOutput(output.id)" />

                <div class="min-w-0">
                  <div class="truncate font-medium">{{ output.name }}</div>
                  <div class="text-xs opacity-70">{{ output.serviceName }}</div>
                </div>
              </div>

              <div class="flex items-center gap-2">
                <app-button
                  aria-label="Configure exhibit options"
                  title="Options"
                  text=""
                  icon="settings"
                  color="Ghost"
                  size="Small"
                  shape="Circle"
                  classes="btn-ghost btn-circle btn-sm"
                  [disabled]="!output.optionCount"
                  (click)="onOpenOptions(output.serviceId)" />
              </div>
            </div>
          }

          @if (!outputs().length) {
            <div class="opacity-70">No exhibits found.</div>
          }
        }
      </div>
    </app-card>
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
