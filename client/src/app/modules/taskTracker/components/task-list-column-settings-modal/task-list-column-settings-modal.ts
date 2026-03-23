import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  output,
  signal,
} from '@angular/core';

import { Icon } from 'app/components/icon/icon';

import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';

@Component({
  selector: 'app-task-list-column-settings-modal',
  imports: [CommonModule, Icon],
  template: `
    <div class="flex min-h-0 flex-col gap-4" [class.h-full]="!embedded()">
      <div class="flex items-center justify-between">
        <div>
          <p class="text-xs font-bold text-base-content/50 uppercase">Project Columns</p>
          <p class="text-lg font-bold text-base-content">Customize which fields are shown</p>
          <p class="text-xs font-semibold text-base-content/60">
            Changes here impact all users on this project.
          </p>
        </div>
      </div>

      <div class="flex min-h-0 flex-col gap-4" [class.flex-1]="!embedded()">
        <div
          class="overflow-y-auto rounded-2xl border border-base-200 bg-base-100 shadow-sm"
          [class.flex-1]="!embedded()">
          @for (column of sortedColumns(); track column.columnKey) {
            <div
              class="flex items-center gap-3 border-b border-base-200 px-3 py-2 last:border-0"
              draggable="true"
              (dragstart)="onDragStart($event, column.columnKey)"
              (dragover)="onDragOver($event)"
              (drop)="onDrop($event, column.columnKey)">
              <button
                type="button"
                class="btn btn-circle cursor-move text-base-content/50 btn-ghost btn-xs">
                <app-icon iconCode="drag_indicator" />
              </button>
              <input
                type="checkbox"
                class="toggle toggle-sm"
                [checked]="column.isVisible"
                (change)="toggleVisibility(column.columnKey)" />
              <div class="flex flex-1 flex-col overflow-hidden">
                <span class="truncate font-medium">{{ column.label }}</span>
                <span class="text-[10px] font-bold text-base-content/50 uppercase">{{
                  column.columnType
                }}</span>
              </div>
              <span class="text-[11px] font-semibold text-base-content/40"
                >#{{ column.sortOrder + 1 }}</span
              >
            </div>
          }
        </div>

        <div class="flex items-center justify-between gap-3">
          <button class="btn btn-outline btn-sm" type="button" (click)="onReset()">
            <app-icon iconCode="restart_alt" class="text-sm" />
            Reset to defaults
          </button>
        </div>
      </div>
    </div>
  `,
  host: {
    class: 'block min-w-0',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskListColumnSettingsModal {
  /** The complete set of columns for the project */
  readonly columns = input.required<TaskListColumnViewModel[]>();
  readonly embedded = input(false);

  /** Emitted when the user saves column changes */
  readonly save = output<TaskListColumnViewModel[]>();

  /** Emitted when the user requests a reset */
  readonly resetRequested = output<void>();

  /** Emitted when the modal should close */
  readonly closeRequested = output<void>();

  protected readonly localColumns = signal<TaskListColumnViewModel[]>([]);

  protected readonly sortedColumns = computed(() =>
    [...this.localColumns()].sort((a, b) => a.sortOrder - b.sortOrder),
  );

  constructor() {
    effect(() => {
      const incoming = this.columns();
      this.localColumns.set([...incoming].sort((a, b) => a.sortOrder - b.sortOrder));
    });
  }

  protected toggleVisibility(columnKey: string) {
    this.localColumns.update((cols) =>
      cols.map((col) =>
        col.columnKey === columnKey ? { ...col, isVisible: !col.isVisible } : col,
      ),
    );

    this.onSave();
  }

  protected onDragStart(event: DragEvent, columnKey: string) {
    event.dataTransfer?.setData('text/plain', columnKey);
    event.dataTransfer?.setDragImage(new Image(), 0, 0);
  }

  protected onDragOver(event: DragEvent) {
    event.preventDefault();
  }

  protected onDrop(event: DragEvent, targetKey: string) {
    event.preventDefault();
    const sourceKey = event.dataTransfer?.getData('text/plain');
    if (!sourceKey || sourceKey === targetKey) return;

    this.localColumns.update((cols) => {
      const next = [...cols];
      const sourceIndex = next.findIndex((c) => c.columnKey === sourceKey);
      const targetIndex = next.findIndex((c) => c.columnKey === targetKey);

      if (sourceIndex === -1 || targetIndex === -1) {
        return cols;
      }

      const [moved] = next.splice(sourceIndex, 1);
      next.splice(targetIndex, 0, moved);

      return next.map((col, index) => ({ ...col, sortOrder: index }));
    });

    this.onSave();
  }

  protected onSave() {
    this.save.emit(this.sortedColumns());
  }

  protected onReset() {
    this.resetRequested.emit();
  }
}
