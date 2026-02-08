import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { DashboardViewModel } from '../../../dataDashboards/viewmodels';

@Component({
  selector: 'app-dashboard-list',
  imports: [CommonModule, Button, Card, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-button
      text="Add Dashboard"
      color="Primary"
      icon="add"
      [fab]="true"
      (click)="addClick.emit()" />
    <app-card>
      <div class="overflow-x-auto">
        <table class="table w-full">
          <thead>
            <tr>
              <th class="w-8"></th>
              <th>Name</th>
              <th>Description</th>
              <th class="text-center">Visible</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (dashboard of sortedDashboards(); track dashboard.id; let idx = $index) {
              <tr [class.opacity-50]="draggedOverIndex() === idx" class="transition-opacity">
                <td
                  title="Drag to reorder"
                  class="cursor-grab text-center active:cursor-grabbing"
                  draggable="true"
                  (dragstart)="onDragStart($event, idx)"
                  (dragover)="onDragOver($event, idx)"
                  (dragleave)="onDragLeave()"
                  (drop)="onDrop($event, idx)">
                  <app-icon iconCode="drag_indicator" />
                </td>
                <td>{{ dashboard.name }}</td>
                <td>{{ dashboard.description || '-' }}</td>
                <td>
                  @if (dashboard.isPublic) {
                    <div class="flex justify-center">
                      <app-icon iconCode="check" />
                    </div>
                  }
                </td>
                <td class="flex justify-end gap-2">
                  <app-button
                    text=""
                    classes="btn-soft"
                    icon="list"
                    title="Manage Content"
                    shape="Square"
                    color="Info"
                    size="Small"
                    (click)="charts.emit(dashboard)" />
                  <app-button
                    text=""
                    classes="btn-soft"
                    icon="edit"
                    title="Edit"
                    shape="Square"
                    color="Secondary"
                    size="Small"
                    (click)="edit.emit(dashboard)" />
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </app-card>
  `,
})
export class DashboardListComponent {
  readonly dashboards = input.required<DashboardViewModel[]>();

  /** Emitted when the user requests creating a new dashboard. */
  readonly addClick = output<void>();
  /** Emitted when a dashboard should be opened for editing. */
  readonly edit = output<DashboardViewModel>();
  /** Emitted when chart management should be opened for a dashboard. */
  readonly charts = output<DashboardViewModel>();
  /** Emitted with dashboards in their updated order after drag-and-drop reordering. */
  readonly reorder = output<{ dashboards: DashboardViewModel[] }>();

  private readonly draggedIndex = signal<number | null>(null);
  protected readonly draggedOverIndex = signal<number | null>(null);
  protected readonly sortedDashboards = computed(() =>
    [...this.dashboards()].sort((a, b) => a.displayOrder - b.displayOrder),
  );

  protected onDragStart(event: DragEvent, index: number): void {
    this.draggedIndex.set(index);
    if (event.dataTransfer) {
      event.dataTransfer.effectAllowed = 'move';
    }
  }

  protected onDragOver(event: DragEvent, index: number): void {
    event.preventDefault();
    if (event.dataTransfer) {
      event.dataTransfer.dropEffect = 'move';
    }
    this.draggedOverIndex.set(index);
  }

  protected onDragLeave(): void {
    this.draggedOverIndex.set(null);
  }

  protected onDrop(event: DragEvent, dropIndex: number): void {
    event.preventDefault();
    this.draggedOverIndex.set(null);

    const dragIndex = this.draggedIndex();
    if (dragIndex === null || dragIndex === dropIndex) {
      return;
    }

    const sorted = this.sortedDashboards();
    const reorderedDashboards = [...sorted];
    const [draggedDashboard] = reorderedDashboards.splice(dragIndex, 1);
    reorderedDashboards.splice(dropIndex, 0, draggedDashboard);

    const dashboardsWithUpdatedOrder = reorderedDashboards.map((dashboard, idx) => ({
      ...dashboard,
      displayOrder: idx,
    }));

    this.reorder.emit({ dashboards: dashboardsWithUpdatedOrder });
    this.draggedIndex.set(null);
  }
}
