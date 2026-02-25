import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import {
  CardViewModel,
  ChartViewModel,
  SectionViewModel,
  TableViewModel,
} from '../../../dataDashboards/viewmodels';

export type DashboardItem = ChartViewModel | CardViewModel | SectionViewModel | TableViewModel;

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
        <app-button text="Add Table" color="Primary" size="Small" (click)="addTableClick.emit()" />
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
                <th>Title / Content</th>
                <th>Type</th>
                <th>Visible</th>
                <th>Metrics</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (
                item of sortedItems();
                track item.id +
                  '-' +
                  (isSection(item)
                    ? 'section'
                    : isChart(item)
                      ? 'chart'
                      : isTable(item)
                        ? 'table'
                        : 'card');
                let idx = $index
              ) {
                <tr
                  [class.opacity-50]="draggedOverIndex() === idx"
                  [class.bg-primary/10]="isSection(item)"
                  [class.bg-primary/30]="isSection(item) && draggedOverSection() === item.id"
                  [class.bg-success/20]="
                    !isSection(item) &&
                    !isInSection(item) &&
                    draggedOverRootItem() &&
                    draggedOverIndex() === idx
                  "
                  [class.border-l-8]="isInSection(item)"
                  [class.border-l-primary/30]="isInSection(item)"
                  [class.ring-4]="
                    (isSection(item) && draggedOverSection() === item.id) ||
                    (!isSection(item) &&
                      !isInSection(item) &&
                      draggedOverRootItem() &&
                      draggedOverIndex() === idx)
                  "
                  [class.ring-primary]="isSection(item) && draggedOverSection() === item.id"
                  [class.ring-success]="
                    !isSection(item) &&
                    !isInSection(item) &&
                    draggedOverRootItem() &&
                    draggedOverIndex() === idx
                  "
                  [class.animate-pulse]="recentlyDroppedItemId() === item.id"
                  [class.bg-accent/30]="recentlyDroppedItemId() === item.id"
                  (dragover)="onDragOver($event)"
                  (dragenter)="onDragEnter($event, idx)"
                  (dragleave)="onDragLeave($event)"
                  (drop)="onDrop($event, idx)"
                  class="transition-all">
                  <td class="cursor-grab text-center active:cursor-grabbing">
                    <div draggable="true" (dragstart)="onDragStart($event, idx)">
                      <app-icon iconCode="drag_indicator" />
                    </div>
                  </td>
                  <td [class.pl-4]="isInSection(item)">
                    @if (isSection(item)) {
                      <div class="relative flex items-center gap-2">
                        <button
                          type="button"
                          class="flex h-6 w-6 items-center justify-center rounded transition-all hover:bg-primary/20"
                          (click)="toggleSection(item.id)">
                          <app-icon
                            iconCode="expand_more"
                            class="transition-transform duration-200"
                            [class.rotate-270]="isSectionCollapsed(item.id)" />
                        </button>
                        <app-icon iconCode="folder" class="text-primary" />
                        <span class="font-semibold">{{
                          formatTitle(item.title || item.content)
                        }}</span>
                        @if (draggedOverSection() === item.id) {
                          <span
                            class="absolute left-full ml-4 rounded bg-primary/90 px-3 py-1 text-sm font-semibold whitespace-nowrap text-primary-content backdrop-blur-sm"
                            >Drop here to add to section</span
                          >
                        }
                      </div>
                    } @else if (isInSection(item)) {
                      <div class="flex items-center gap-2 pl-8">
                        <app-icon iconCode="subdirectory_arrow_right" class="text-primary/60" />
                        <span>{{ formatTitle(item.title) }}</span>
                      </div>
                    } @else {
                      <div class="relative flex items-center gap-2">
                        <span>{{ formatTitle(item.title) }}</span>
                        @if (
                          !isSection(item) &&
                          !isInSection(item) &&
                          draggedOverRootItem() &&
                          draggedOverIndex() === idx
                        ) {
                          <span
                            class="absolute left-full ml-4 rounded bg-success/90 px-3 py-1 text-sm font-semibold whitespace-nowrap text-success-content backdrop-blur-sm"
                            >Drop here to remove from section</span
                          >
                        }
                      </div>
                    }
                  </td>
                  <td>
                    @if (isSection(item)) {
                      <span class="font-semibold text-primary">Section</span>
                    } @else if (isChart(item)) {
                      {{ getChartTypeName()(item.chartTypeId) }}
                    } @else if (isTable(item)) {
                      Table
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
                    } @else if (isTable(item)) {
                      {{ item.metricId ? 1 : 0 }}
                    } @else {
                      1
                    }
                  </td>
                  <td class="flex gap-2">
                    <app-button
                      text=""
                      classes="btn-soft"
                      icon="edit"
                      title="Edit"
                      color="Secondary"
                      size="Small"
                      shape="Square"
                      (click)="isSection(item) ? editSection.emit(item) : edit.emit(item)" />
                    @if (isChart(item)) {
                      <app-button
                        text=""
                        classes="btn-soft"
                        icon="analytics"
                        title="Metrics"
                        color="Info"
                        size="Small"
                        shape="Square"
                        (click)="metrics.emit(item)" />
                    }
                    @if (!isSection(item) && !isChart(item)) {
                      <app-button
                        text=""
                        classes="btn-soft"
                        icon="content_copy"
                        title="Duplicate"
                        color="Info"
                        size="Small"
                        shape="Square"
                        (click)="duplicate.emit(item)" />
                    }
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
  /** Dashboard sections used to group and position child items in the list. */
  readonly sections = input<SectionViewModel[]>([]);
  readonly metricsCount = input<Map<number, number>>(new Map());
  readonly getChartTypeName = input.required<(id: number) => string>();
  readonly getCardTypeName = input.required<(id: number) => string>();

  /** Emitted when the user requests creating a new section. */
  readonly addSectionClick = output<void>();
  /** Emitted when the user requests creating a new chart. */
  readonly addChartClick = output<void>();
  /** Emitted when the user requests creating a new card. */
  readonly addCardClick = output<void>();
  /** Emitted when the user requests creating a new table. */
  readonly addTableClick = output<void>();
  /** Emitted when an item should be opened for editing. */
  readonly edit = output<DashboardItem>();
  /** Emitted when a section should be edited directly. */
  readonly editSection = output<SectionViewModel>();
  /** Emitted when chart metric configuration should be opened for a chart item. */
  readonly metrics = output<ChartViewModel>();
  /** Emitted when an item should be duplicated. */
  readonly duplicate = output<DashboardItem>();
  /** Emitted with the new ordered item list after drag-and-drop reordering. */
  readonly reorder = output<{ items: DashboardItem[] }>();

  private readonly draggedIndex = signal<number | null>(null);
  protected readonly draggedOverIndex = signal<number | null>(null);
  protected readonly draggedOverSection = signal<number | null>(null);
  protected readonly draggedOverRootItem = signal<boolean>(false);
  protected readonly recentlyDroppedItemId = signal<number | null>(null);
  protected readonly collapsedSections = signal<Set<number>>(new Set());

  protected readonly sortedItems = computed(() => {
    const items = this.items();
    const sections = this.sections();

    const rootItems = items.filter((item) => {
      const sectionId = 'sectionId' in item ? item.sectionId : null;
      return sectionId === null;
    });

    const topLevelItems = [...sections, ...rootItems].sort(
      (a, b) => a.displayOrder - b.displayOrder,
    );

    const result: DashboardItem[] = [];

    for (const item of topLevelItems) {
      result.push(item);

      if (this.isSection(item) && !this.isSectionCollapsed(item.id)) {
        const sectionItems = items
          .filter((child) => {
            const sectionId = 'sectionId' in child ? child.sectionId : null;
            return sectionId === item.id;
          })
          .sort((a, b) => a.displayOrder - b.displayOrder);
        result.push(...sectionItems);
      }
    }

    return result;
  });

  protected formatTitle(title: string | null | undefined): string {
    if (!title) return '';

    // Handle double-encoded JSON strings (e.g., from duplicated cards)
    let processedTitle: string | object = title;
    let suffix = '';

    // If it's a string that looks like JSON, try to parse it
    if (typeof processedTitle === 'string' && processedTitle.trim().startsWith('{')) {
      // Check if there's a suffix like " (Copy)" after the JSON
      const copyMatch = processedTitle.match(/^(\{.+\})\s*(\(.+\))$/);
      if (copyMatch) {
        processedTitle = copyMatch[1];
        suffix = ' ' + copyMatch[2];
      }

      try {
        const parsed = JSON.parse(processedTitle);
        // If parsing succeeded and it's an object, use it
        if (typeof parsed === 'object' && parsed !== null) {
          processedTitle = parsed;
        }
      } catch {
        // If parsing fails, continue with the original string
      }
    }

    return TiptapUtils.getPlainText(processedTitle) + suffix;
  }

  protected isChart(item: DashboardItem): item is ChartViewModel {
    return 'chartTypeId' in item;
  }

  protected isTable(item: DashboardItem): item is TableViewModel {
    return !this.isSection(item) && !this.isChart(item) && !('cardTypeId' in item);
  }

  protected isSection(item: DashboardItem): item is SectionViewModel {
    return 'columnCount' in item && 'isCollapsible' in item;
  }

  protected isInSection(item: DashboardItem): boolean {
    if (this.isSection(item)) return false;
    const sectionId = 'sectionId' in item ? item.sectionId : null;
    return sectionId !== null;
  }

  protected getMetricsCount(chartId: number): number {
    return this.metricsCount().get(chartId) || 0;
  }

  protected toggleSection(sectionId: number): void {
    this.collapsedSections.update((set) => {
      const newSet = new Set(set);
      if (newSet.has(sectionId)) {
        newSet.delete(sectionId);
      } else {
        newSet.add(sectionId);
      }
      return newSet;
    });
  }

  protected isSectionCollapsed(sectionId: number): boolean {
    return this.collapsedSections().has(sectionId);
  }

  protected onDragStart(event: DragEvent, index: number): void {
    this.draggedIndex.set(index);
    if (event.dataTransfer) {
      event.dataTransfer.effectAllowed = 'move';
      event.dataTransfer.setData('text/plain', index.toString());
    }
  }

  protected onDragEnter(event: DragEvent, index: number): void {
    event.preventDefault();
    if (this.draggedIndex() === null || this.draggedIndex() === index) return;

    const items = this.sortedItems();
    const hoveredItem = items[index];
    const draggedItem = this.draggedIndex() !== null ? items[this.draggedIndex()!] : null;

    if (hoveredItem && draggedItem && this.isSection(hoveredItem) && !this.isSection(draggedItem)) {
      this.draggedOverSection.set(hoveredItem.id);
      this.draggedOverIndex.set(null);
      this.draggedOverRootItem.set(false);
    } else if (
      hoveredItem &&
      draggedItem &&
      !this.isSection(hoveredItem) &&
      !this.isInSection(hoveredItem) &&
      this.isInSection(draggedItem)
    ) {
      this.draggedOverSection.set(null);
      this.draggedOverIndex.set(index);
      this.draggedOverRootItem.set(true);
    } else {
      this.draggedOverSection.set(null);
      this.draggedOverIndex.set(index);
      this.draggedOverRootItem.set(false);
    }
  }

  protected onDragOver(event: DragEvent): void {
    event.preventDefault();
    if (event.dataTransfer) {
      event.dataTransfer.dropEffect = 'move';
    }
  }

  protected onDragLeave(event: DragEvent): void {
    const relatedTarget = event.relatedTarget as HTMLElement;
    const currentTarget = event.currentTarget as HTMLElement;

    if (relatedTarget && currentTarget.contains(relatedTarget)) {
      return;
    }

    this.draggedOverIndex.set(null);
    this.draggedOverSection.set(null);
    this.draggedOverRootItem.set(false);
  }

  protected onDrop(event: DragEvent, dropIndex: number): void {
    event.preventDefault();
    const dragIndex = this.draggedIndex();
    const draggedOverSectionId = this.draggedOverSection();
    const isRemovingFromSection = this.draggedOverRootItem();

    this.draggedOverIndex.set(null);
    this.draggedOverSection.set(null);
    this.draggedOverRootItem.set(false);
    this.draggedIndex.set(null);

    if (dragIndex === null) return;

    const items = this.sortedItems();
    const draggedItem = items[dragIndex];
    const dropTarget = items[dropIndex];

    this.recentlyDroppedItemId.set(draggedItem.id);
    setTimeout(() => this.recentlyDroppedItemId.set(null), 1500);

    if (draggedOverSectionId !== null && dropTarget && this.isSection(dropTarget)) {
      if (this.isSection(draggedItem)) return;

      const allItems = [...this.items()];
      const allSections = [...this.sections()];
      const itemToUpdate = allItems.find((i) => i.id === draggedItem.id);
      if (!itemToUpdate) return;

      const sectionItems = allItems.filter((item) => {
        const sectionId = 'sectionId' in item ? item.sectionId : null;
        return sectionId === draggedOverSectionId;
      });

      const maxDisplayOrder =
        sectionItems.length > 0
          ? Math.max(...sectionItems.map((i) => i.displayOrder))
          : dropTarget.displayOrder;

      const updatedItem = {
        ...itemToUpdate,
        sectionId: draggedOverSectionId,
        displayOrder: maxDisplayOrder + 1,
      };

      const reorderedItems = allItems.map((item) =>
        item.id === updatedItem.id ? updatedItem : item,
      );

      this.reorder.emit({ items: [...reorderedItems, ...allSections] });
    } else if (isRemovingFromSection && this.isInSection(draggedItem)) {
      const allItems = [...this.items()];
      const allSections = [...this.sections()];
      const itemToUpdate = allItems.find((i) => i.id === draggedItem.id);
      if (!itemToUpdate) return;

      const updatedItem = {
        ...itemToUpdate,
        sectionId: null,
        displayOrder: dropTarget.displayOrder,
      };

      const reorderedItems = allItems.map((item) =>
        item.id === updatedItem.id ? updatedItem : item,
      );

      this.reorder.emit({ items: [...reorderedItems, ...allSections] });
    } else if (dragIndex !== dropIndex) {
      const itemsList = [...items];
      const [movedItem] = itemsList.splice(dragIndex, 1);
      itemsList.splice(dropIndex, 0, movedItem);

      const reorderedItems = itemsList.map((item, index) => ({
        ...item,
        displayOrder: index,
      }));

      this.reorder.emit({ items: reorderedItems });
    }
  }
}
