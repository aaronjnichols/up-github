import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DueDiligenceServiceViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

@Component({
  selector: 'app-due-diligence-service-list-card',
  imports: [Button, Card],
  template: `
    <app-card title="Data Downloads">
      <div class="flex flex-col gap-3">
        @if (isLoading()) {
          <div class="flex items-center gap-3 opacity-70">
            <span class="loading loading-sm loading-spinner"></span>
            <span>Loading services…</span>
          </div>
        } @else {
          @for (service of services(); track service.id) {
            <div
              class="flex items-center justify-between gap-3 rounded border border-base-300 bg-base-100 p-3">
              <div class="flex min-w-0 items-center gap-3">
                <input
                  type="checkbox"
                  class="toggle toggle-error"
                  [checked]="selectedServiceIds().has(service.id)"
                  (change)="onToggleService(service.id)" />
                <div class="min-w-0">
                  <div class="truncate font-medium">{{ service.name }}</div>
                </div>
              </div>

              <div class="flex items-center gap-2">
                <app-button
                  aria-label="Configure service options"
                  title="Options"
                  text=""
                  icon="settings"
                  color="Ghost"
                  size="Small"
                  shape="Circle"
                  classes="btn-ghost btn-circle btn-sm"
                  [disabled]="!hasOptions(service)"
                  (click)="onOpenOptions(service.id)" />
              </div>
            </div>
          }

          @if (!services().length) {
            <div class="opacity-70">No services found.</div>
          }
        }
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceServiceListCard {
  /** List of available services */
  readonly services = input.required<DueDiligenceServiceViewModel[]>();

  /** Set of selected service IDs */
  readonly selectedServiceIds = input.required<Set<number>>();

  /** Whether the services are loading */
  readonly isLoading = input(false);

  /** Emitted when a service is toggled */
  readonly serviceToggled = output<number>();

  /** Emitted when the options for a service are requested */
  readonly optionsOpened = output<number>();

  protected onToggleService(id: number) {
    this.serviceToggled.emit(id);
  }

  protected onOpenOptions(id: number) {
    this.optionsOpened.emit(id);
  }

  protected hasOptions(service: DueDiligenceServiceViewModel): boolean {
    return (service.options?.length ?? 0) > 0;
  }
}
