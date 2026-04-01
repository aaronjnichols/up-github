import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { DueDiligenceServiceViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

@Component({
  selector: 'app-due-diligence-service-list-card',
  imports: [Icon],
  template: `
    <div class="flex flex-col gap-2">
      @if (isLoading()) {
        <div class="flex items-center gap-3 py-2 opacity-70">
          <span class="loading loading-sm loading-spinner"></span>
          <span class="text-sm">Loading services…</span>
        </div>
      } @else {
        @for (service of services(); track service.id) {
          <div
            class="flex items-center justify-between gap-3 rounded-box border border-base-300 bg-base-100 px-3 py-2">
            <div class="flex min-w-0 items-center gap-3">
              <input
                type="checkbox"
                class="toggle toggle-primary toggle-sm"
                [checked]="selectedServiceIds().has(service.id)"
                (change)="onToggleService(service.id)" />
              <div class="truncate text-sm">{{ service.name }}</div>
            </div>

            @if (hasOptions(service)) {
              <button
                type="button"
                class="btn btn-circle btn-ghost btn-xs"
                aria-label="Configure service options"
                title="Options"
                (click)="onOpenOptions(service.id)">
                <app-icon iconCode="settings" class="text-base opacity-60" />
              </button>
            }
          </div>
        }

        @if (!services().length) {
          <div class="py-2 text-sm opacity-70">No services found.</div>
        }
      }
    </div>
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
