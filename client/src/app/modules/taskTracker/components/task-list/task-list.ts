import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { AgGridAngular, ICellRendererAngularComp } from 'ag-grid-angular';
import {
  ColDef,
  colorSchemeDark,
  GridApi,
  GridOptions,
  GridReadyEvent,
  ICellRendererParams,
  RowClickedEvent,
  themeQuartz,
  ValueFormatterParams,
  ValueGetterParams,
} from 'ag-grid-enterprise';

import { Icon } from 'app/components/icon/icon';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';

import { Task } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';
import { RefreshButton } from '../refresh-button/refresh-button';
import { TaskAssigneeRenderer } from '../task-assignee-renderer/task-assignee-renderer';
import { TaskPriorityRenderer } from '../task-priority-renderer/task-priority-renderer';
import { TaskStatusRenderer } from '../task-status-renderer/task-status-renderer';

@Component({
  selector: 'app-task-list',
  imports: [AgGridAngular, CommonModule, Icon, RefreshButton],
  template: `
    <div class="flex h-full flex-col bg-base-100">
      <div class="relative min-h-0 flex-1 overflow-hidden">
        <ag-grid-angular
          class="task-tracker-grid h-full w-full"
          [rowData]="tasks()"
          [columnDefs]="columnDefs()"
          [gridOptions]="gridOptions"
          [theme]="theme()"
          (gridReady)="onGridReady($event)"
          (rowClicked)="onRowClicked($event)"></ag-grid-angular>

        @if (isLoading()) {
          <div
            class="absolute inset-0 z-30 flex items-center justify-center gap-3 bg-base-100/60 backdrop-blur-[2px]">
            <span class="loading loading-md loading-spinner text-primary"></span>
            <span class="text-xs font-semibold tracking-wider text-base-content/70 uppercase"
              >Loading</span
            >
          </div>
        }

        @if (!isLoading() && tasks().length === 0) {
          <div
            class="absolute inset-0 z-20 flex flex-col items-center justify-center bg-base-100 text-base-content/30">
            <app-icon iconCode="task_alt" class="mb-4 text-success opacity-20" />
            <p class="text-lg font-semibold">No tasks found</p>
          </div>
        }
      </div>

      <div class="mt-2 flex items-center justify-between bg-base-100/95">
        <button
          id="addTaskButton"
          (click)="addTask.emit()"
          class="flex cursor-pointer items-center gap-2 rounded-xl px-4 py-3 text-sm font-bold text-primary transition-colors hover:bg-primary/10">
          <app-icon iconCode="add" class="text-xs" />
          <span>Add Task</span>
        </button>

        <app-refresh-button
          tooltip="Refresh Tasks"
          [loading]="isLoading()"
          (refresh)="refresh.emit()" />
      </div>
    </div>
  `,
  host: {
    class: 'block w-full h-full outline-none',
    tabindex: '0',
    '(keydown)': 'onKeyDown($event)',
  },
  styles: [
    `
      :host ::ng-deep .task-tracker-grid .ag-cell {
        display: flex !important;
        align-items: center !important;
        padding-top: 0 !important;
        padding-bottom: 0 !important;
        border: none !important;
        overflow: hidden !important;
      }
      :host ::ng-deep .task-tracker-grid .ag-cell-value:not(.ag-cell) {
        display: block !important;
        width: 100% !important;
        min-width: 0 !important;
        overflow: hidden !important;
        text-overflow: ellipsis !important;
        white-space: nowrap !important;
        line-height: normal !important;
      }
      :host ::ng-deep .task-tracker-grid .ag-row .ag-cell .ag-cell-value {
        display: block !important;
        width: 100% !important;
        min-width: 0 !important;
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskList {
  /** Tasks to render */
  readonly tasks = input<Task[]>([]);

  /** Columns to display, already filtered to visible ones */
  readonly visibleColumns = input<TaskListColumnViewModel[]>([]);

  /** Whether the list is loading */
  readonly isLoading = input(false);

  /** Emitted when a task completion is toggled */
  readonly toggleComplete = output<Task>();

  /** Emitted when a task is selected for editing */
  readonly edit = output<Task>();

  /** Emitted when the add task action is triggered */
  readonly addTask = output<void>();

  /** Emitted when the refresh action is triggered */
  readonly refresh = output<void>();

  private readonly themeSwitcher = inject(ThemeSwitcher);
  private readonly elementRef = inject(ElementRef<HTMLElement>);
  private gridApi?: GridApi<Task>;

  protected readonly focusedTaskId = signal<number | null>(null);

  protected readonly sortedColumns = computed(() =>
    [...this.visibleColumns()].sort((a, b) => a.sortOrder - b.sortOrder),
  );

  protected readonly theme = signal(themeQuartz);
  protected readonly themeQuartzDark = themeQuartz.withPart(colorSchemeDark);

  protected readonly columnDefs = computed<ColDef<Task>[]>(() => {
    const columns = this.sortedColumns();
    const firstDataColumnKey = columns.find(
      (col) => col.columnKey !== 'system:QuickComplete',
    )?.columnKey;
    const cols: ColDef<Task>[] = [
      {
        headerName: '',
        width: 40,
        minWidth: 40,
        maxWidth: 40,
        pinned: 'left',
        resizable: false,
        sortable: false,
        cellRenderer: TaskIndicatorRenderer,
      },
      ...columns.map((col) => {
        const isFirst = col.columnKey === firstDataColumnKey;
        if (col.columnKey === 'system:QuickComplete') {
          return {
            headerName: '',
            width: 60,
            minWidth: 60,
            maxWidth: 60,
            pinned: 'right' as const,
            resizable: false,
            sortable: false,
            cellRenderer: TaskActionBtnRenderer,
          } as ColDef<Task>;
        }

        return {
          headerName: col.label,
          field: col.columnKey as keyof Task,
          flex: isFirst ? 1 : undefined,
          minWidth: isFirst ? 200 : 120,
          sortable: true,
          resizable: true,
          rowDrag: false,
          comparator:
            col.columnKey === 'system:Priority'
              ? (valueA: string, valueB: string) => {
                  const priorityOrder: Record<string, number> = { High: 3, Medium: 2, Low: 1 };
                  const a = priorityOrder[valueA] || 0;
                  const b = priorityOrder[valueB] || 0;
                  return a - b;
                }
              : undefined,
          valueGetter: (params: ValueGetterParams<Task>) =>
            this.getSortableValue(params.data!, col.columnKey),
          valueFormatter: (params: ValueFormatterParams<Task>) => {
            if (params.value instanceof Date) {
              return params.value.toLocaleDateString();
            }
            return params.value;
          },
          cellRenderer:
            col.columnKey === 'system:Status'
              ? TaskStatusRenderer
              : col.columnKey === 'system:Priority'
                ? TaskPriorityRenderer
                : col.columnKey === 'system:AssignedTo'
                  ? TaskAssigneeRenderer
                  : TaskTextRenderer,
          cellClass: isFirst ? 'font-medium text-sm' : 'text-xs text-base-content/70',
        };
      }),
    ];
    return cols;
  });

  protected readonly gridOptions: GridOptions<Task> = {
    rowHeight: 48,
    headerHeight: 48,
    rowSelection: { mode: 'singleRow', enableClickSelection: true, checkboxes: false },
    rowClass: 'group/row',
    suppressCellFocus: true,
    getRowId: (params) => params.data.id.toString(),
    context: { componentParent: this },
    defaultColDef: {
      suppressHeaderMenuButton: true,
    },
  };

  private readonly focusEffect = effect(() => {
    if (!this.isLoading() && this.tasks().length > 0 && this.gridApi) {
      const activeElement = document.activeElement;
      const isTyping =
        activeElement instanceof HTMLInputElement || activeElement instanceof HTMLTextAreaElement;

      if (!isTyping) {
        this.focusFirstTask();
        this.elementRef.nativeElement.focus();
      }
    }
  });

  private readonly themeEffect = effect(() => {
    const siteTheme = this.themeSwitcher.selectedTheme();
    if (siteTheme.toLowerCase() === 'dark') {
      this.theme.set(this.themeQuartzDark);
    } else {
      this.theme.set(themeQuartz);
    }
  });

  private readonly rowDataEffect = effect(() => {
    const rowData = this.tasks();
    this.gridApi?.setGridOption('rowData', rowData);
    this.gridApi?.refreshCells({ force: true });
    this.gridApi?.redrawRows();
  });

  protected onGridReady(params: GridReadyEvent<Task>): void {
    this.gridApi = params.api;
    this.focusFirstTask();
  }

  protected onRowClicked(event: RowClickedEvent<Task>): void {
    if (event.data) {
      this.focusedTaskId.set(event.data.id);
      this.edit.emit(event.data);
    }
  }

  protected onKeyDown(event: KeyboardEvent): void {
    if (!this.gridApi) return;

    const displayedTasks: Task[] = [];
    this.gridApi.forEachNodeAfterFilterAndSort((node) => {
      if (node.data) displayedTasks.push(node.data);
    });

    if (displayedTasks.length === 0) return;

    const currentIndex = displayedTasks.findIndex((t) => t.id === this.focusedTaskId());

    if (event.key === 'j' || event.key === 'ArrowDown') {
      const nextIndex = currentIndex < displayedTasks.length - 1 ? currentIndex + 1 : 0;
      this.focusAndSelectTask(displayedTasks[nextIndex]);
      event.preventDefault();
    } else if (event.key === 'k' || event.key === 'ArrowUp') {
      const prevIndex = currentIndex > 0 ? currentIndex - 1 : displayedTasks.length - 1;
      this.focusAndSelectTask(displayedTasks[prevIndex]);
      event.preventDefault();
    } else if (event.key === 'Enter' && currentIndex !== -1) {
      this.edit.emit(displayedTasks[currentIndex]);
      event.preventDefault();
    } else if (event.key.toLowerCase() === 'm' && !event.ctrlKey && !event.metaKey) {
      if (currentIndex !== -1) {
        this.toggleComplete.emit(displayedTasks[currentIndex]);
        event.preventDefault();
      }
    }
  }

  private focusAndSelectTask(task: Task): void {
    this.focusedTaskId.set(task.id);
    const node = this.gridApi?.getRowNode(task.id.toString());
    if (node) {
      node.setSelected(true);
      this.gridApi?.ensureIndexVisible(node.rowIndex!);
    }
  }

  public focusFirstTask(focusNatively = false): void {
    if (!this.gridApi) return;

    const displayedTasks: Task[] = [];
    this.gridApi.forEachNodeAfterFilterAndSort((node) => {
      if (node.data) displayedTasks.push(node.data);
    });

    if (displayedTasks.length > 0) {
      this.focusAndSelectTask(displayedTasks[0]);

      if (focusNatively) {
        this.elementRef.nativeElement.focus();
      }
    }
  }

  public updateTask(task: Task): void {
    if (!this.gridApi) return;

    const rowNode = this.gridApi.getRowNode(task.id.toString());
    if (rowNode) {
      rowNode.setData(task);
    }
  }

  protected formatCell(task: Task, columnKey: string): string {
    const value = this.getSortableValue(task, columnKey);

    if (value === null || value === undefined) {
      return '';
    }

    if (value instanceof Date) {
      return value.toLocaleDateString();
    }

    if (typeof value === 'boolean') {
      return value ? 'Yes' : 'No';
    }

    return `${value}`;
  }

  private getSortableValue(
    task: Task,
    columnKey: string,
  ): string | number | boolean | Date | undefined {
    switch (columnKey) {
      case 'system:Id':
        return task.id;
      case 'system:Title':
        return task.title;
      case 'system:Project':
        return task.projectName ?? 'Personal';
      case 'system:Description':
        return task.description;
      case 'system:Status':
        return task.status;
      case 'system:Priority':
        return task.priority;
      case 'system:AssignedTo':
        return task.assignees.map((a) => a.user.displayName).join(', ');
      case 'system:DueDate':
        return task.dueDate ? new Date(task.dueDate) : undefined;
      case 'system:CreatedBy':
        return task.createdBy;
      case 'system:CreatedUtc':
        return task.createdUtc ? new Date(task.createdUtc) : undefined;
      default: {
        if (!columnKey.startsWith('custom:')) return undefined;
        const id = Number.parseInt(columnKey.replace('custom:', ''));
        const custom = (task.customFieldValues ?? []).find((c) => c.customFieldDefinitionId === id);
        if (!custom) return undefined;
        if (custom.optionValue) return custom.optionValue;
        if (custom.textValue) return custom.textValue;
        if (custom.numberValue !== undefined && custom.numberValue !== null)
          return Number(custom.numberValue);
        if (custom.booleanValue !== undefined && custom.booleanValue !== null)
          return custom.booleanValue;
        return undefined;
      }
    }
  }
}

@Component({
  selector: 'app-task-indicator-renderer',
  imports: [CommonModule],
  template: `
    <div
      class="h-1.5 w-1.5 rounded-full bg-primary opacity-0 group-[.ag-row-selected]/row:opacity-100"></div>
  `,
  host: {
    class: 'flex items-center justify-center h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskIndicatorRenderer implements ICellRendererAngularComp {
  agInit(): void {
    return;
  }

  refresh(): boolean {
    return true;
  }
}

@Component({
  selector: 'app-task-action-btn-renderer',
  imports: [CommonModule, Icon],
  template: `
    <button
      class="btn flex btn-circle items-center justify-center text-lg opacity-0 btn-ghost transition-opacity btn-xs group-hover/row:opacity-100 group-[.ag-row-selected]/row:opacity-100"
      (click)="onToggle($event)"
      [title]="isCompleted() ? 'Mark Incomplete' : 'Mark Complete'"
      [attr.aria-label]="isCompleted() ? 'Mark Incomplete' : 'Mark Complete'">
      <app-icon
        [iconCode]="isCompleted() ? 'undo' : 'check_circle'"
        [class.text-success]="isCompleted()"
        class="text-lg" />
    </button>
  `,
  host: {
    class: 'flex items-center justify-center h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskActionBtnRenderer implements ICellRendererAngularComp {
  protected params!: ICellRendererParams<Task>;
  protected readonly isCompleted = signal(false);

  agInit(params: ICellRendererParams<Task>): void {
    this.params = params;
    this.isCompleted.set(params.data?.status === 'Completed');
  }

  refresh(params: ICellRendererParams<Task>): boolean {
    this.params = params;
    this.isCompleted.set(params.data?.status === 'Completed');
    return true;
  }

  onToggle(event: MouseEvent) {
    event.stopPropagation();
    (this.params.context.componentParent as TaskList).toggleComplete.emit(this.params.data!);
  }
}

@Component({
  selector: 'app-task-text-renderer',
  template: `
    <span class="block min-w-0 overflow-hidden text-ellipsis whitespace-nowrap">
      {{ value }}
    </span>
  `,
  host: {
    class: 'flex h-full w-full min-w-0 items-center',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskTextRenderer implements ICellRendererAngularComp {
  protected value = '';

  agInit(params: ICellRendererParams): void {
    const rawValue = params.valueFormatted ?? params.value;
    this.value = rawValue === null || rawValue === undefined ? '' : `${rawValue}`;
  }

  refresh(params: ICellRendererParams): boolean {
    this.agInit(params);
    return true;
  }
}
