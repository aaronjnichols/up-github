import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { Projects } from '../../components/projects/projects';

type ViewState = 'Active' | 'Inactive' | 'Budget Warning' | 'Missing Work Orders';

@Component({
  selector: 'app-projects-view',
  imports: [Projects],
  template: `<div class="flex h-full w-full flex-col">
    <div class="flex shrink-0 items-center border-b border-base-300 bg-base-100 p-2">
      <button
        (click)="updateViewState('Active')"
        class="btn rounded-r-none btn-sm"
        [class.btn-active]="viewState() === 'Active'"
        [class.btn-primary]="viewState() === 'Active'"
        type="button"
        title="View Active Projects">
        Active
      </button>
      <button
        (click)="updateViewState('Inactive')"
        class="btn rounded-none btn-sm"
        [class.btn-active]="viewState() === 'Inactive'"
        [class.btn-primary]="viewState() === 'Inactive'"
        type="button"
        title="View Inactive Projects">
        Inactive
      </button>
      <button
        (click)="updateViewState('Budget Warning')"
        class="btn rounded-none btn-sm"
        [class.btn-active]="viewState() === 'Budget Warning'"
        [class.btn-primary]="viewState() === 'Budget Warning'"
        type="button"
        title="View Project Budget Warnings">
        Budget Warning
      </button>
      <button
        (click)="updateViewState('Missing Work Orders')"
        class="btn rounded-l-none btn-sm"
        [class.btn-active]="viewState() === 'Missing Work Orders'"
        [class.btn-primary]="viewState() === 'Missing Work Orders'"
        type="button"
        title="View Missing Work Orders">
        Missing Work Orders
      </button>
    </div>
    <div class="min-h-0 flex-1 overflow-auto p-2">
      <app-project-review-projects [viewState]="viewState()" />
    </div>
  </div>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectsView {
  protected readonly viewState = signal<ViewState>('Active');

  updateViewState(viewState: ViewState) {
    this.viewState.set(viewState);
  }
}
