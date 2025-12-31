import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { DropDown } from 'app/components/dropdown/dropdown';
import { ProjectReviewService } from 'app/modules/projectReview/services/project-review-service';
import { Employee } from 'app/modules/projectReview/viewmodels/employee';

/**
 * Component for selecting a project manager
 */
@Component({
  selector: 'app-project-manager-selector',
  imports: [DropDown],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dropdown
      [items]="projectManagers()"
      [placeholder]="'Select a project manager'"
      (selectionChange)="onManagerSelected($event)"
      class="w-56">
      <ng-template #selected let-item>
        <div class="font-medium">{{ item.firstName }} {{ item.lastName }}</div>
      </ng-template>
      <ng-template #item let-item let-selected="selected">
        <div class="px-4 py-3">
          <div class="font-medium">{{ item.firstName }} {{ item.lastName }}</div>
        </div>
      </ng-template>
    </app-dropdown>
  `,
})
export class ProjectManagerSelectorComponent {
  protected readonly projectReviewService = inject(ProjectReviewService);

  protected readonly projectManagers = computed<Employee[]>(() => {
    if (this.projectReviewService.projectManagers.isLoading()) {
      return [] as Employee[];
    }
    return this.projectReviewService.projectManagers.value()!;
  });

  /** Currently selected project manager */
  readonly selectedProjectManager = input<Employee | null>(null);

  /** Emitted when a project manager is selected */
  readonly projectManagerSelected = output<Employee>();

  protected onManagerSelected(pm: Employee): void {
    this.projectManagerSelected.emit(pm);
  }
}
