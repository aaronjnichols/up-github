import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { Chargeability } from '../../components/chargeability/chargeability';

type ViewState = 'Summary' | 'Details';

@Component({
  selector: 'app-chargeability-view',
  imports: [Chargeability],
  template: `<div class="flex h-full w-full flex-col">
    <div class="flex shrink-0 items-center border-b border-base-300 bg-base-100 p-2">
      <button
        (click)="updateViewState('Summary')"
        class="btn rounded-r-none btn-sm"
        [class.btn-active]="viewState() === 'Summary'"
        [class.btn-primary]="viewState() === 'Summary'"
        type="button"
        title="View Chargeability Summary">
        Summary
      </button>
      <button
        (click)="updateViewState('Details')"
        class="btn rounded-l-none btn-sm"
        [class.btn-active]="viewState() === 'Details'"
        [class.btn-primary]="viewState() === 'Details'"
        type="button"
        title="View Chargeability Details">
        Details
      </button>
      @if (viewState() === 'Details') {
        <div class="ml-4 flex gap-2" id="status-legend">
          <span class="legend-item bg-red-500 text-red-100">Overhead</span>
          <span class="legend-item border border-base-200 bg-yellow-600 text-yellow-100"
            >Proposal</span
          >
          <span class="legend-item bg-neutral-900 text-gray-100">Direct</span>
        </div>
      }
    </div>
    <div class="min-h-0 flex-1 overflow-auto p-2">
      <app-chargeability [viewState]="viewState()" />
    </div>
  </div>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChargeabilityView {
  protected readonly viewState = signal<ViewState>('Summary');

  updateViewState(viewState: ViewState) {
    this.viewState.set(viewState);
  }
}
