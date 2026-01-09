import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import {
  CardViewModel,
  ChartViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';

export type DashboardItem = ChartViewModel | CardViewModel | SectionViewModel;

@Component({
  selector: 'app-dashboard-items-list',
  imports: [CommonModule, Button, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="my-4 space-y-4">
      <div class="mb-4 flex items-center justify-end gap-2">
        <app-button
          text="Add Section"
          color="Primary"
          size="Small"
          (click)="addSectionClick.emit()" />
        <app-button text="Add Chart" color="Primary" size="Small" (click)="addChartClick.emit()" />
        <app-button text="Add Card" color="Primary" size="Small" (click)="addCardClick.emit()" />
      </div>

      @if (sortedItems().length === 0) {
        <div class="py-8 text-center text-base-content/50">
          <p>No charts or cards yet. Create one to get started.</p>
        </div>
      } @else {
        <div class="overflow-x-auto">
          <table class="table w-full">
            <thead>
              <tr>
                <th class="w-8"></th>
                <th>Title</th>
                <th>Type</th>
                <th>Visible</th>
                <th>Metrics</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (
                item of sortedItems();
                track item.id +
                  '-' +
                  (isSection(item) ? 'section' : isChart(item) ? 'chart' : 'card');
                let idx = $index
              ) {
                <tr
                  [class.opacity-50]="draggedOverIndex() === idx"
                  [class.bg-base-200]="isSection(item)"
                  class="transition-opacity">
                  <td
                    class="cursor-grab text-center active:cursor-grabbing"
                    draggable="true"
                    (dragstart)="onDragStart($event, idx)"
                    (dragover)="onDragOver($event, idx)"
                    (dragleave)="onDragLeave()"
                    (drop)="onDrop($event, idx)">
                    <app-icon iconCode="drag_indicator" />
                  </td>
                  <td>
                    @if (isSection(item)) {
                      <strong>📦 {{ item.title }}</strong>
                    } @else {
                      {{ item.title }}
                    }
                  </td>
                  <td>
                    @if (isSection(item)) {
                      Section
                    } @else if (isChart(item)) {
                      {{ getChartTypeName()(item.chartTypeId) }}
                    } @else {
                      {{ getCardTypeName()(item.cardTypeId) }}
                    }
                  </td>
                  <td>
                    @if (item.isActive) {
                      <app-icon iconCode="check" />
                    }
                  </td>
                  <td>
                    @if (isSection(item)) {
                      -
                    } @else if (isChart(item)) {
                      {{ getMetricsCount(item.id) }}
                    } @else {
                      1
                    }
                  </td>
                  <td class="flex gap-2">
                    <app-button
                      text="Edit"
                      color="Secondary"
                      size="Small"
                      (click)="isSection(item) ? editSection.emit(item) : edit.emit(item)" />
                    @if (isChart(item)) {
                      <app-button
                        text="Metrics"
                        color="Info"
                        size="Small"
                        (click)="metrics.emit(item)" />
                    }
                    <app-button
                      text="Delete"
                      color="Error"
                      size="Small"
                      (click)="isSection(item) ? deleteSection.emit(item) : delete.emit(item)" />
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </div>
  `,
})
export class DashboardItemsListComponent {
  readonly items = input.required<DashboardItem[]>();
  readonly sections = input<SectionViewModel[]>([]);
  readonly metricsCount = input<Map<number, number>>(new Map());
  readonly getChartTypeName = input.required<(id: number) => string>();
  readonly getCardTypeName = input.required<(id: number) => string>();

  readonly addSectionClick = output<void>();
  readonly addChartClick = output<void>();
  readonly addCardClick = output<void>();
  readonly edit = output<DashboardItem>();
  readonly editSection = output<SectionViewModel>();
  readonly metrics = output<ChartViewModel>();
  readonly delete = output<DashboardItem>();
  readonly deleteSection = output<SectionViewModel>();
  readonly reorder = output<{ items: DashboardItem[] }>();

  private readonly draggedIndex = signal<number | null>(null);
  protected readonly draggedOverIndex = signal<number | null>(null);
  protected readonly sortedItems = computed(() => {
    const items = this.items();
    const sections = this.sections();
    const allItems = [...items, ...sections] as DashboardItem[];
    return allItems.sort((a, b) => a.displayOrder - b.displayOrder);
  });

  protected isChart(item: DashboardItem): item is ChartViewModel {
    return 'chartTypeId' in item;
  }

  protected isSection(item: DashboardItem): item is SectionViewModel {
    return 'columnCount' in item && 'isCollapsible' in item;
  }

  protected getMetricsCount(chartId: number): number {
    return this.metricsCount().get(chartId) || 0;
  }

  protected onDragStart(event: DragEvent, index: number): void {
    this.draggedIndex.set(index);
    if (event.dataTransfer) {
      event.dataTransfer.effectAllowed = 'move';
      event.dataTransfer.setData('text/plain', index.toString());
    }
  }

  protected onDragOver(event: DragEvent, index: number): void {
    event.preventDefault();
    if (this.draggedIndex() === null || this.draggedIndex() === index) return;

    this.draggedOverIndex.set(index);
    if (event.dataTransfer) {
      event.dataTransfer.dropEffect = 'move';
    }
  }

  protected onDragLeave(): void {
    this.draggedOverIndex.set(null);
  }

  protected onDrop(event: DragEvent, dropIndex: number): void {
    event.preventDefault();
    this.draggedOverIndex.set(null);
    const dragIndex = this.draggedIndex();

    if (dragIndex === null || dragIndex === dropIndex) return;

    const items = [...this.sortedItems()];
    const [movedItem] = items.splice(dragIndex, 1);
    items.splice(dropIndex, 0, movedItem);

    // Update display orders
    const reorderedItems = items.map((item, index) => ({
      ...item,
      displayOrder: index,
    }));

    this.reorder.emit({ items: reorderedItems });
    this.draggedIndex.set(null);
  }
}
