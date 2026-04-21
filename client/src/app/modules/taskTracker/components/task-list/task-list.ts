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
  viewChild,
} from '@angular/core';
import { AgGridAngular, ICellEditorAngularComp, ICellRendererAngularComp } from 'ag-grid-angular';
import {
  CellClassParams,
  CellClickedEvent,
  CellValueChangedEvent,
  ColDef,
  colorSchemeDark,
  EditableCallbackParams,
  GridApi,
  GridOptions,
  GridReadyEvent,
  ICellEditorParams,
  ICellRendererParams,
  IsRowValidDropPositionParams,
  RowClickedEvent,
  RowDragEndEvent,
  themeQuartz,
  ValueFormatterParams,
  ValueGetterParams,
  ValueSetterParams,
} from 'ag-grid-enterprise';

import { DatePicker } from 'app/components/date-picker/date-picker';
import { Icon } from 'app/components/icon/icon';
import { SingleUserPicker } from 'app/components/user/single-user-picker/single-user-picker';
import { UserInfo, UserSearchResult } from 'app/models/user';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';

import {
  isTaskDueDateOverdue,
  normalizeDateOnlyString,
  toNoonIsoDateString,
} from '../../utils/date-utils';
import { CustomFieldDefinition, TaskCustomFieldValue } from '../../viewmodels/custom-field';
import { StatusDefinition, Task, TaskAssignee } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';
import { RefreshButton } from '../refresh-button/refresh-button';
import { TaskAssigneeOptionRenderer } from '../task-assignee-option-renderer/task-assignee-option-renderer';
import { TaskAssigneeRenderer } from '../task-assignee-renderer/task-assignee-renderer';
import { TaskPriorityRenderer } from '../task-priority-renderer/task-priority-renderer';
import { TaskStatusRenderer } from '../task-status-renderer/task-status-renderer';

type AssigneeOption = { id: string; email: string; displayName: string; photoUrl?: string };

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
          (cellClicked)="onCellClicked($event)"
          (rowClicked)="onRowClicked($event)"
          (cellValueChanged)="onCellValueChanged($event)"
          (rowDragEnd)="onRowDragEnd($event)"></ag-grid-angular>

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

      <div class="mt-2 flex items-center justify-between bg-base-100/95 px-2">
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
      :host ::ng-deep .task-tracker-grid .task-tracker-overdue-date {
        color: var(--color-atwell-red) !important;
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
  readonly customFieldDefinitions = input<CustomFieldDefinition[]>([]);

  /** Whether the list is loading */
  readonly isLoading = input(false);
  readonly personalSubTasksEnabled = input(false);
  readonly projectSubTasksEnabled = input<Map<number, boolean>>(new Map());
  readonly projectSubTaskAssigneesEnabled = input<Map<number, boolean>>(new Map());
  readonly statusDefinitions = input<StatusDefinition[]>([]);
  readonly projectStatuses = input<Map<number, StatusDefinition[]>>(new Map());
  readonly assigneeOptions = input<AssigneeOption[]>([]);
  readonly projectAssigneeOptions = input<Map<number, AssigneeOption[]>>(new Map());
  readonly readOnlyTaskIds = input<Set<number>>(new Set());
  readonly enforceProjectAssigneeOptions = input(false);

  /** Emitted when a task completion is toggled */
  readonly toggleComplete = output<Task>();

  /** Emitted when a task is selected for editing */
  readonly edit = output<Task>();

  /** Emitted when the add task action is triggered */
  readonly addTask = output<void>();

  /** Emitted when a new sub-task should be created */
  readonly createSubTask = output<number>();

  /** Emitted when the refresh action is triggered */
  readonly refresh = output<void>();
  readonly statusChanged = output<{ taskId: number; newStatus: string }>();
  readonly priorityChanged = output<{ taskId: number; newPriority: Task['priority'] }>();
  readonly assigneesChanged = output<{
    taskId: number;
    assignees: TaskAssignee[];
  }>();
  readonly dueDateChanged = output<{ taskId: number; dueDate: string | null }>();
  readonly customFieldValuesChanged = output<{
    taskId: number;
    customFieldValues: TaskCustomFieldValue[];
  }>();
  readonly taskReordered = output<{
    taskOrders: { taskId: number; orderIndex: number }[];
    movedTaskId: number;
  }>();

  private readonly themeSwitcher = inject(ThemeSwitcher);
  private readonly elementRef = inject(ElementRef<HTMLElement>);
  private gridApi?: GridApi<Task>;
  private pendingFocusedTaskId: number | null = null;
  private suppressNextRowClickEdit = false;

  protected readonly focusedTaskId = signal<number | null>(null);

  protected readonly sortedColumns = computed(() =>
    [...this.visibleColumns()].sort((a, b) => a.sortOrder - b.sortOrder),
  );
  protected readonly statusOptions = computed(() => this.getStatusOptions());
  protected readonly availableAssignees = computed(() => {
    if (this.assigneeOptions().length > 0) {
      return [...this.assigneeOptions()].sort((a, b) => a.displayName.localeCompare(b.displayName));
    }
    const byEmail = new Map<
      string,
      { id: string; email: string; displayName: string; photoUrl?: string }
    >();
    for (const task of this.tasks()) {
      for (const assignee of task.assignees) {
        const key = assignee.user.email.toLowerCase();
        if (!byEmail.has(key)) {
          byEmail.set(key, {
            id: assignee.user.id,
            email: assignee.user.email,
            displayName: assignee.user.displayName,
            photoUrl: assignee.user.photoUrl,
          });
        }
      }
    }
    return Array.from(byEmail.values()).sort((a, b) => a.displayName.localeCompare(b.displayName));
  });
  protected readonly allRenderableAssigneeOptions = computed(() => {
    const optionsByEmail = new Map<string, AssigneeOption>();
    for (const assignee of this.availableAssignees()) {
      optionsByEmail.set(assignee.email.toLowerCase(), assignee);
    }
    for (const projectAssignees of this.projectAssigneeOptions().values()) {
      for (const assignee of projectAssignees) {
        const key = assignee.email.toLowerCase();
        if (!optionsByEmail.has(key)) {
          optionsByEmail.set(key, assignee);
        }
      }
    }
    return Array.from(optionsByEmail.values()).sort((a, b) =>
      a.displayName.localeCompare(b.displayName),
    );
  });
  protected readonly assigneeDisplayNameByEmail = computed(() => {
    const byEmail = new Map<string, string>();
    for (const assignee of this.allRenderableAssigneeOptions()) {
      byEmail.set(assignee.email.toLowerCase(), assignee.displayName);
    }
    return byEmail;
  });

  protected readonly theme = signal(themeQuartz);
  protected readonly themeQuartzDark = themeQuartz.withPart(colorSchemeDark);
  protected readonly customFieldDefinitionById = computed(
    () => new Map(this.customFieldDefinitions().map((field) => [field.id, field])),
  );

  protected readonly columnDefs = computed<ColDef<Task>[]>(() => {
    const columns = this.sortedColumns().filter((col) => col.columnKey !== 'system:Title');
    const firstDataColumnKey = columns.find(
      (col) => col.columnKey !== 'system:QuickComplete',
    )?.columnKey;
    const cols: ColDef<Task>[] = [
      {
        headerName: '',
        width: 50,
        minWidth: 50,
        maxWidth: 50,
        pinned: 'left',
        resizable: false,
        sortable: false,
        rowDrag: (params) => !this.isTaskReadOnly(params.data),
        cellRenderer: TaskIndicatorRenderer,
      },
      ...columns.map((col) => {
        const isFirst = col.columnKey === firstDataColumnKey;
        const editableCustomField = this.getEditableCustomFieldDefinition(col.columnKey);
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
          colId: col.columnKey,
          headerName: col.label,
          field: col.columnKey as keyof Task,
          filter: this.isDateColumnKey(col.columnKey) ? 'agDateColumnFilter' : true,
          filterParams: this.isDateColumnKey(col.columnKey)
            ? {
                buttons: ['clear', 'apply'],
                closeOnApply: true,
              }
            : undefined,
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
          valueGetter: (params: ValueGetterParams<Task>) => {
            if (!params.data) {
              return undefined;
            }
            return this.getSortableValue(params.data, col.columnKey);
          },
          valueSetter: (params: ValueSetterParams<Task>) => {
            if (!params.data) {
              return false;
            }
            if (this.isTaskReadOnly(params.data)) {
              return false;
            }
            if (col.columnKey === 'system:Status') {
              const nextStatus = `${params.newValue ?? ''}`.trim();
              if (!nextStatus || params.data.status === nextStatus) {
                return false;
              }
              params.data.status = nextStatus;
              return true;
            }
            if (col.columnKey === 'system:Priority') {
              const nextPriority = `${params.newValue ?? ''}`.trim() as Task['priority'];
              if (
                !['Low', 'Medium', 'High'].includes(nextPriority) ||
                params.data.priority === nextPriority
              ) {
                return false;
              }
              params.data.priority = nextPriority;
              return true;
            }
            if (col.columnKey === 'system:AssignedTo') {
              if (!this.canEditAssignedTo(params.data)) {
                return false;
              }

              const nextAssigneeEmail = `${params.newValue ?? ''}`.trim();

              if (nextAssigneeEmail === '__unassigned__') {
                if (params.data.assignees.length === 0) {
                  return false;
                }
                params.data.assignees = [];
                return true;
              }

              const assignee = this.getEligibleAssignees(params.data).find(
                (candidate) => candidate.email.toLowerCase() === nextAssigneeEmail.toLowerCase(),
              );

              if (!assignee) {
                return false;
              }

              if (
                params.data.assignees.some(
                  (a) => a.user.email.toLowerCase() === assignee.email.toLowerCase(),
                )
              ) {
                return false;
              }

              params.data.assignees = [
                ...params.data.assignees,
                {
                  id: 0,
                  createdUtc: Date.now(),
                  user: {
                    id: assignee.id,
                    email: assignee.email,
                    displayName: assignee.displayName,
                    photoUrl: assignee.photoUrl,
                  },
                },
              ];

              return true;
            }
            if (col.columnKey === 'system:DueDate') {
              const nextDueDate = this.normalizeDateOnlyString(params.newValue);
              const currentDueDate = this.normalizeDateOnlyString(params.data.dueDate);
              if (currentDueDate === nextDueDate) {
                return false;
              }
              params.data.dueDate = nextDueDate || undefined;
              return true;
            }
            if (editableCustomField) {
              return this.updateTaskCustomFieldValue(
                params.data,
                editableCustomField,
                params.newValue,
              );
            }
            return false;
          },
          valueFormatter: (params: ValueFormatterParams<Task>) => {
            const val = params.value;
            if (val === null || val === undefined || val === '') {
              return '';
            }
            if (val instanceof Date) {
              return val.toLocaleDateString();
            }
            if (typeof val === 'string' && this.isDateColumnKey(col.columnKey)) {
              const isoStr = toNoonIsoDateString(val);
              if (isoStr) {
                const date = new Date(isoStr);
                return isNaN(date.getTime()) ? val : date.toLocaleDateString();
              }
            }
            return val;
          },
          cellRenderer:
            col.columnKey === 'system:Status'
              ? TaskStatusRenderer
              : col.columnKey === 'system:Priority'
                ? TaskPriorityRenderer
                : col.columnKey === 'system:AssignedTo'
                  ? TaskAssigneeRenderer
                  : TaskTextRenderer,
          cellClass: (params: CellClassParams<Task>) => {
            const baseClass = isFirst ? 'font-medium text-sm' : 'text-xs text-base-content/70';
            const classes = [baseClass];
            if (col.columnKey === 'system:DueDate' && this.isTaskOverdue(params.data)) {
              classes.push('task-tracker-overdue-date');
            }
            if (
              ((col.columnKey === 'system:Status' ||
                col.columnKey === 'system:Priority' ||
                col.columnKey === 'system:AssignedTo' ||
                col.columnKey === 'system:DueDate') &&
                this.canEditColumn(params.data, col.columnKey)) ||
              this.isEditableCustomFieldColumn(col.columnKey, params.data)
            ) {
              classes.push('cursor-pointer');
            }
            return classes.join(' ');
          },
          editable: (params: EditableCallbackParams<Task>) => {
            return this.canEditColumn(params.data, col.columnKey);
          },
          singleClickEdit: this.isSingleClickEditableColumn(col.columnKey),
          cellEditor:
            col.columnKey === 'system:Status' ||
            col.columnKey === 'system:Priority' ||
            col.columnKey === 'system:AssignedTo'
              ? 'agRichSelectCellEditor'
              : col.columnKey === 'system:DueDate'
                ? TaskDueDateEditor
                : editableCustomField?.fieldType === 'Date'
                  ? TaskDueDateEditor
                  : editableCustomField?.fieldType === 'Employee'
                    ? TaskCustomEmployeeEditor
                    : undefined,
          cellEditorPopup:
            col.columnKey === 'system:DueDate' || this.isEditableCustomFieldColumn(col.columnKey),
          cellEditorPopupPosition:
            col.columnKey === 'system:DueDate' || this.isEditableCustomFieldColumn(col.columnKey)
              ? ('under' as const)
              : undefined,
          cellEditorParams:
            col.columnKey === 'system:Status'
              ? {
                  values: (params: ICellEditorParams<Task>) => this.getStatusOptions(params.data),
                  cellRenderer: TaskStatusRenderer,
                }
              : col.columnKey === 'system:Priority'
                ? {
                    values: ['Low', 'Medium', 'High'],
                    cellRenderer: TaskPriorityRenderer,
                  }
                : col.columnKey === 'system:AssignedTo'
                  ? {
                      values: (params: ICellEditorParams<Task>) => {
                        return [
                          '__unassigned__',
                          ...this.getEligibleAssignees(params.data).map(
                            (assignee) => assignee.email,
                          ),
                        ];
                      },
                      cellRenderer: TaskAssigneeOptionRenderer,
                      cellRendererParams: {
                        assigneeOptions: this.allRenderableAssigneeOptions(),
                      },
                      formatValue: (value: string) =>
                        value === '__unassigned__'
                          ? 'Unassigned'
                          : this.assigneeDisplayNameByEmail().get(value.toLowerCase()) || value,
                    }
                  : editableCustomField?.fieldType === 'Date'
                    ? {
                        fieldLabel: editableCustomField.label ?? col.label,
                      }
                    : editableCustomField?.fieldType === 'Employee'
                      ? {
                          customFieldDefinitionId: editableCustomField.id,
                          fieldLabel: editableCustomField.label ?? col.label,
                        }
                      : undefined,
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
    stopEditingWhenCellsLoseFocus: true,
    getRowId: (params) => params.data.id.toString(),
    context: { componentParent: this },
    rowDragManaged: true,
    isRowValidDropPosition: (params) => this.isValidDropPosition(params),
    animateRows: true,
    treeData: true,
    getDataPath: (data: Task) =>
      data.parentTaskId ? [data.parentTaskId.toString(), data.id.toString()] : [data.id.toString()],
    autoGroupColumnDef: {
      headerName: 'Task',
      minWidth: 300,
      flex: 1,
      cellRendererParams: {
        suppressCount: true,
        padding: 20,
      },
      sortable: true,
      resizable: true,
      valueGetter: (params) => params.data?.title,
      cellClass: 'font-medium text-sm',
    },
    defaultColDef: {
      suppressHeaderMenuButton: true,
    },
    getContextMenuItems: (params) => {
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      const result: (string | any)[] = ['copy', 'copyWithHeaders', 'paste', 'separator', 'export'];
      if (params.node?.data) {
        const task = params.node.data;
        if (this.canCreateSubTask(task)) {
          result.unshift({
            name: 'Add Sub-task',
            icon: '<i class="material-icons" style="font-size: 16px;">add</i>',
            action: () => {
              this.createSubTask.emit(task.id);
            },
          });
          result.unshift('separator');
        }
        result.unshift({
          name: this.isTaskReadOnly(task) ? 'View Task' : 'Edit Task',
          icon: '<i class="material-icons" style="font-size: 16px;">edit</i>',
          action: () => {
            this.edit.emit(task);
          },
        });
      }
      return result;
    },
  };

  private getStatusOptions(task?: Task): string[] {
    if (task?.projectId) {
      const projectStatuses = this.projectStatuses().get(task.projectId);
      if (projectStatuses && projectStatuses.length > 0) {
        return this.ensureStatusIncluded(this.getOrderedStatusNames(projectStatuses), task.status);
      }
    }

    const configuredStatuses = this.getOrderedStatusNames(this.statusDefinitions());
    if (configuredStatuses.length > 0) {
      return this.ensureStatusIncluded(configuredStatuses, task?.status);
    }

    const taskStatuses = Array.from(
      new Set(
        this.tasks()
          .map((item) => item.status)
          .filter((status) => !!status),
      ),
    );
    return this.ensureStatusIncluded(taskStatuses, task?.status);
  }

  private getOrderedStatusNames(statuses: StatusDefinition[]): string[] {
    const sortedStatuses = [...statuses].sort((a, b) => a.sortOrder - b.sortOrder);
    const completedIndex = sortedStatuses.findIndex((status) => status.name === 'Completed');
    if (completedIndex !== -1 && completedIndex !== sortedStatuses.length - 1) {
      const [completed] = sortedStatuses.splice(completedIndex, 1);
      sortedStatuses.push(completed);
    }
    return sortedStatuses.map((status) => status.name).filter((statusName) => !!statusName);
  }

  private ensureStatusIncluded(statuses: string[], currentStatus?: string): string[] {
    if (!currentStatus) {
      return statuses;
    }
    if (statuses.includes(currentStatus)) {
      return statuses;
    }
    return [...statuses, currentStatus];
  }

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
    if (this.pendingFocusedTaskId !== null) {
      this.tryFocusTaskById(this.pendingFocusedTaskId);
    }
  });

  protected onGridReady(params: GridReadyEvent<Task>): void {
    this.gridApi = params.api;
    if (this.pendingFocusedTaskId !== null) {
      this.tryFocusTaskById(this.pendingFocusedTaskId);
      return;
    }
    this.focusFirstTask();
  }

  protected onCellClicked(event: CellClickedEvent<Task>): void {
    const clickedTask = this.resolveTaskFromCellClickEvent(event);
    if (clickedTask) {
      this.focusedTaskId.set(clickedTask.id);
      if (
        event.data &&
        this.canEditColumn(event.data, event.column.getColId()) &&
        event.rowIndex !== null
      ) {
        this.suppressNextRowClickEdit = true;
        this.gridApi?.startEditingCell({
          rowIndex: event.rowIndex,
          colKey: event.column.getColId(),
        });
        return;
      }
      this.edit.emit(clickedTask);
    }
  }

  protected onRowClicked(event: RowClickedEvent<Task>): void {
    if (this.suppressNextRowClickEdit) {
      this.suppressNextRowClickEdit = false;
      return;
    }
    const clickedTask = event.data;
    if (!clickedTask) {
      return;
    }
    const clickTarget = event.event?.target;
    const columnId =
      clickTarget instanceof HTMLElement
        ? (clickTarget.closest('.ag-cell')?.getAttribute('col-id') ?? '')
        : '';
    if (columnId && this.canEditColumn(clickedTask, columnId) && event.rowIndex !== null) {
      return;
    }
    if (!columnId) {
      this.focusedTaskId.set(clickedTask.id);
      this.edit.emit(clickedTask);
    }
  }

  protected onCellValueChanged(event: CellValueChangedEvent<Task>) {
    if (!event.data) {
      return;
    }
    if (this.isTaskReadOnly(event.data)) {
      return;
    }

    this.gridApi?.refreshCells({ rowNodes: [event.node], force: true });
    setTimeout(() => {
      this.gridApi?.redrawRows({ rowNodes: [event.node] });
    }, 0);

    const columnId = event.column.getColId();
    if (columnId === 'system:Status') {
      const nextStatus = `${event.newValue ?? ''}`.trim();
      const previousStatus = `${event.oldValue ?? ''}`.trim();
      if (!nextStatus || previousStatus === nextStatus) {
        return;
      }
      this.statusChanged.emit({ taskId: event.data.id, newStatus: nextStatus });
    }
    if (columnId === 'system:Priority') {
      const nextPriority = `${event.newValue ?? ''}`.trim() as Task['priority'];
      const previousPriority = `${event.oldValue ?? ''}`.trim() as Task['priority'];
      if (!['Low', 'Medium', 'High'].includes(nextPriority) || previousPriority === nextPriority) {
        return;
      }
      this.priorityChanged.emit({ taskId: event.data.id, newPriority: nextPriority });
    }
    if (columnId === 'system:AssignedTo') {
      this.assigneesChanged.emit({ taskId: event.data.id, assignees: event.data.assignees });
    }
    if (columnId === 'system:DueDate') {
      const nextDueDate = toNoonIsoDateString(event.data.dueDate);
      const previousDueDate = toNoonIsoDateString(event.oldValue);
      if (nextDueDate === previousDueDate) {
        return;
      }
      this.dueDateChanged.emit({ taskId: event.data.id, dueDate: nextDueDate ?? null });
      return;
    }
    if (this.isEditableCustomFieldColumn(columnId, event.data)) {
      this.customFieldValuesChanged.emit({
        taskId: event.data.id,
        customFieldValues: [...(event.data.customFieldValues ?? [])],
      });
    }
  }

  protected onRowDragEnd(event: RowDragEndEvent<Task>): void {
    if (
      event.overIndex === undefined ||
      event.overIndex === null ||
      !event.overNode ||
      !event.node.data
    ) {
      return;
    }
    if (this.isTaskReadOnly(event.node.data)) {
      return;
    }

    const displayedTasks: Task[] = [];
    this.gridApi?.forEachNodeAfterFilterAndSort((node) => {
      if (node.data) displayedTasks.push(node.data);
    });

    if (displayedTasks.length === 0) {
      return;
    }

    const sourceParentTaskId = event.node.data.parentTaskId ?? null;
    const siblingTasks = displayedTasks.filter(
      (task) => (task.parentTaskId ?? null) === sourceParentTaskId,
    );
    const taskOrders = siblingTasks.map((task, index) => ({
      taskId: task.id,
      orderIndex: index,
    }));

    this.taskReordered.emit({ movedTaskId: event.node.data.id, taskOrders });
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
        if (this.canToggleComplete(displayedTasks[currentIndex])) {
          this.toggleComplete.emit(displayedTasks[currentIndex]);
        }
        event.preventDefault();
      }
    }
  }

  private focusAndSelectTask(task: Task): void {
    this.focusedTaskId.set(task.id);
    this.tryFocusTaskById(task.id);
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

  public focusTaskById(taskId: number): void {
    if (!Number.isInteger(taskId) || taskId <= 0) {
      return;
    }
    this.focusedTaskId.set(taskId);
    if (!this.tryFocusTaskById(taskId)) {
      this.pendingFocusedTaskId = taskId;
    }
  }

  public updateTask(task: Task): void {
    if (!this.gridApi) return;

    const rowNode = this.gridApi.getRowNode(task.id.toString());
    if (rowNode) {
      rowNode.setData(task);
    }
  }

  public removeAssignee(taskId: number, userEmail: string): void {
    const node = this.gridApi?.getRowNode(taskId.toString());
    if (!node || !node.data) return;
    if (this.isTaskReadOnly(node.data)) return;

    const nextAssignees = node.data.assignees.filter(
      (a) => a.user.email.toLowerCase() !== userEmail.toLowerCase(),
    );

    this.assigneesChanged.emit({ taskId, assignees: nextAssignees });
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

  public canToggleComplete(task: Task | null | undefined): boolean {
    return !this.isTaskReadOnly(task);
  }

  private isTaskOverdue(task: Task | null | undefined): boolean {
    return isTaskDueDateOverdue(task?.dueDate, task?.status);
  }

  private tryFocusTaskById(taskId: number): boolean {
    const node = this.gridApi?.getRowNode(taskId.toString());
    if (!node) {
      return false;
    }
    node.setSelected(true);
    this.gridApi?.ensureIndexVisible(node.rowIndex!);
    this.pendingFocusedTaskId = null;
    return true;
  }

  private canEditColumn(task: Task | null | undefined, columnKey: string): boolean {
    if (this.isTaskReadOnly(task)) {
      return false;
    }
    if (columnKey === 'system:Status' || columnKey === 'system:Priority') {
      return true;
    }
    if (columnKey === 'system:AssignedTo') {
      return this.canEditAssignedTo(task);
    }
    if (columnKey === 'system:DueDate') {
      return true;
    }
    if (this.isEditableCustomFieldColumn(columnKey, task)) {
      return true;
    }
    return false;
  }

  private isTaskReadOnly(task: Task | null | undefined): boolean {
    return !!task && this.readOnlyTaskIds().has(task.id);
  }

  private resolveTaskFromCellClickEvent(event: CellClickedEvent<Task>): Task | null {
    if (event.data) {
      return event.data;
    }
    if (event.node?.data) {
      return event.node.data;
    }
    if (event.rowIndex !== null && event.rowIndex !== undefined) {
      const rowTask = this.gridApi?.getDisplayedRowAtIndex(event.rowIndex)?.data;
      if (rowTask) {
        return rowTask;
      }
    }
    const nodeId = Number.parseInt(event.node?.id ?? '', 10);
    if (Number.isInteger(nodeId)) {
      const nodeTask = this.tasks().find((task) => task.id === nodeId);
      if (nodeTask) {
        return nodeTask;
      }
    }
    const key = event.node?.key;
    if (!key) {
      return null;
    }
    const taskId = Number.parseInt(key, 10);
    if (!Number.isInteger(taskId)) {
      return null;
    }
    return this.tasks().find((task) => task.id === taskId) ?? null;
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
      case 'system:DueDate': {
        const isoStr = toNoonIsoDateString(task.dueDate);
        return isoStr ? new Date(isoStr) : undefined;
      }
      case 'system:CreatedBy':
        return task.createdBy;
      case 'system:CreatedUtc':
        return task.createdUtc ? new Date(task.createdUtc) : undefined;
      default: {
        if (!columnKey.startsWith('custom:')) return undefined;
        const id = Number.parseInt(columnKey.replace('custom:', ''));
        const custom = (task.customFieldValues ?? []).find((c) => c.customFieldDefinitionId === id);
        if (!custom) return undefined;
        if (custom.employeeValue?.displayName) return custom.employeeValue.displayName;
        if (custom.dateValue) {
          const isoStr = toNoonIsoDateString(custom.dateValue);
          return isoStr ? new Date(isoStr) : custom.dateValue;
        }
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

  private normalizeDateOnlyString(value: unknown): string {
    return normalizeDateOnlyString(value);
  }

  private isDateColumnKey(columnKey: string): boolean {
    if (columnKey === 'system:DueDate' || columnKey === 'system:CreatedUtc') {
      return true;
    }
    return this.getCustomFieldDefinition(columnKey)?.fieldType === 'Date';
  }

  private isSingleClickEditableColumn(columnKey: string): boolean {
    if (
      columnKey === 'system:Status' ||
      columnKey === 'system:Priority' ||
      columnKey === 'system:AssignedTo' ||
      columnKey === 'system:DueDate'
    ) {
      return true;
    }
    return this.isEditableCustomFieldColumn(columnKey);
  }

  private getCustomFieldDefinition(columnKey: string): CustomFieldDefinition | null {
    const id = this.parseCustomFieldDefinitionId(columnKey);
    if (!id) {
      return null;
    }
    return this.customFieldDefinitionById().get(id) ?? null;
  }

  private getEditableCustomFieldDefinition(columnKey: string): CustomFieldDefinition | null {
    const field = this.getCustomFieldDefinition(columnKey);
    if (field?.fieldType === 'Date' || field?.fieldType === 'Employee') {
      return field;
    }
    return null;
  }

  private isEditableCustomFieldColumn(columnKey: string, task?: Task | null | undefined): boolean {
    if (task && this.isTaskReadOnly(task)) {
      return false;
    }
    return !!this.getEditableCustomFieldDefinition(columnKey);
  }

  private parseCustomFieldDefinitionId(columnKey: string): number | null {
    if (!columnKey.startsWith('custom:')) {
      return null;
    }
    const id = Number.parseInt(columnKey.replace('custom:', ''), 10);
    return Number.isInteger(id) ? id : null;
  }

  private getTaskCustomFieldValue(
    task: Task,
    customFieldDefinitionId: number,
  ): TaskCustomFieldValue | undefined {
    return task.customFieldValues?.find(
      (field) => field.customFieldDefinitionId === customFieldDefinitionId,
    );
  }

  private updateTaskCustomFieldValue(
    task: Task,
    field: CustomFieldDefinition,
    newValue: unknown,
  ): boolean {
    const existingValue = this.getTaskCustomFieldValue(task, field.id);
    const currentValues = [...(task.customFieldValues ?? [])];
    const existingIndex = currentValues.findIndex(
      (value) => value.customFieldDefinitionId === field.id,
    );

    if (field.fieldType === 'Date') {
      const nextDate = this.normalizeDateOnlyString(newValue);
      const currentDate = this.normalizeDateOnlyString(existingValue?.dateValue);
      if (!existingValue && !nextDate) {
        return false;
      }
      if (currentDate === nextDate) {
        return false;
      }
      const nextFieldValue: TaskCustomFieldValue = {
        id: existingValue?.id,
        customFieldDefinitionId: field.id,
        dateValue: nextDate || undefined,
      };
      if (existingIndex >= 0) {
        currentValues[existingIndex] = nextFieldValue;
      } else {
        currentValues.push(nextFieldValue);
      }
      task.customFieldValues = currentValues;
      return true;
    }

    if (field.fieldType === 'Employee') {
      const nextEmployee = this.normalizeEmployeeValue(newValue);
      const currentEmployee = this.normalizeEmployeeValue(existingValue?.employeeValue);
      if (!existingValue && !nextEmployee) {
        return false;
      }
      if (this.areEmployeeValuesEqual(currentEmployee, nextEmployee)) {
        return false;
      }
      const nextFieldValue: TaskCustomFieldValue = {
        id: existingValue?.id,
        customFieldDefinitionId: field.id,
        employeeValue: nextEmployee,
      };
      if (existingIndex >= 0) {
        currentValues[existingIndex] = nextFieldValue;
      } else {
        currentValues.push(nextFieldValue);
      }
      task.customFieldValues = currentValues;
      return true;
    }

    return false;
  }

  private normalizeEmployeeValue(value: unknown): UserInfo | undefined {
    if (!value || typeof value !== 'object') {
      return undefined;
    }
    const candidate = value as Partial<UserInfo>;
    const id = `${candidate.id ?? ''}`.trim();
    const email = `${candidate.email ?? ''}`.trim();
    if (!id || !email) {
      return undefined;
    }
    const displayName = `${candidate.displayName ?? ''}`.trim() || email;
    return {
      id,
      email,
      displayName,
      department: candidate.department?.trim() || undefined,
      jobTitle: candidate.jobTitle?.trim() || undefined,
      officeLocation: candidate.officeLocation?.trim() || undefined,
      photoUrl: candidate.photoUrl,
    };
  }

  private areEmployeeValuesEqual(
    currentValue: UserInfo | undefined,
    nextValue: UserInfo | undefined,
  ): boolean {
    if (!currentValue && !nextValue) {
      return true;
    }
    if (!currentValue || !nextValue) {
      return false;
    }
    return (
      currentValue.id === nextValue.id &&
      currentValue.email.toLowerCase() === nextValue.email.toLowerCase()
    );
  }

  private isValidDropPosition(params: IsRowValidDropPositionParams<Task>): boolean {
    if (params.position === 'inside') {
      return false;
    }
    const sourceParentTaskId = params.source.data?.parentTaskId ?? null;
    const targetParentTaskId = params.overNode?.data?.parentTaskId ?? null;
    return sourceParentTaskId === targetParentTaskId;
  }

  private canCreateSubTask(task: Task): boolean {
    if (this.isTaskReadOnly(task)) {
      return false;
    }
    if (task.parentTaskId) {
      return false;
    }
    if (task.projectId) {
      return this.projectSubTasksEnabled().get(task.projectId) ?? false;
    }
    return true;
  }

  private canEditAssignedTo(task: Task | null | undefined): boolean {
    if (this.isTaskReadOnly(task)) {
      return false;
    }
    if (!task?.projectId) {
      return false;
    }
    if (!task.parentTaskId) {
      return true;
    }
    return this.projectSubTaskAssigneesEnabled().get(task.projectId) ?? true;
  }

  private getEligibleAssignees(task: Task | null | undefined): AssigneeOption[] {
    const assignedEmails = new Set(
      (task?.assignees ?? []).map((assignee) => assignee.user.email.toLowerCase()),
    );
    const projectId = task?.projectId;
    if (projectId) {
      const projectAssignees = this.projectAssigneeOptions().get(projectId);
      if (projectAssignees) {
        return [...projectAssignees]
          .filter((assignee) => !assignedEmails.has(assignee.email.toLowerCase()))
          .sort((a, b) => a.displayName.localeCompare(b.displayName));
      }
      if (this.enforceProjectAssigneeOptions()) {
        return [];
      }
    }
    return this.availableAssignees().filter(
      (assignee) => !assignedEmails.has(assignee.email.toLowerCase()),
    );
  }

  private toIsoDateString(value: unknown): string | null {
    return toNoonIsoDateString(value);
  }
}

@Component({
  selector: 'app-task-indicator-renderer',
  imports: [CommonModule, Icon],
  template: `
    <div
      class="ag-row-drag flex h-full w-full cursor-grab items-center justify-center active:cursor-grabbing">
      <app-icon iconCode="drag_indicator" class="text-lg text-base-content/40" />
    </div>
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
      [disabled]="!canToggle()"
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
  protected readonly canToggle = signal(true);
  protected readonly isCompleted = signal(false);

  agInit(params: ICellRendererParams<Task>): void {
    this.params = params;
    this.canToggle.set(
      (this.params.context.componentParent as TaskList).canToggleComplete(params.data),
    );
    this.isCompleted.set(params.data?.status === 'Completed');
  }

  refresh(params: ICellRendererParams<Task>): boolean {
    this.params = params;
    this.canToggle.set(
      (this.params.context.componentParent as TaskList).canToggleComplete(params.data),
    );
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
  imports: [CommonModule],
  template: `
    <span class="block min-w-0 overflow-hidden text-ellipsis whitespace-nowrap">
      {{ value() }}
    </span>
  `,
  host: {
    class: 'flex h-full w-full min-w-0 items-center',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskTextRenderer implements ICellRendererAngularComp {
  protected readonly value = signal('');

  agInit(params: ICellRendererParams): void {
    const rawValue = params.valueFormatted ?? params.value;
    this.value.set(rawValue === null || rawValue === undefined ? '' : `${rawValue}`);
  }

  refresh(params: ICellRendererParams): boolean {
    this.agInit(params);
    return true;
  }
}

@Component({
  selector: 'app-task-due-date-editor',
  imports: [DatePicker, Icon],
  template: `
    <div
      class="flex min-w-[220px] flex-col overflow-hidden rounded-xl border border-base-content/10 bg-base-100 shadow-2xl focus:outline-none"
      (click)="onContainerClick($event)"
      (keydown.enter)="onContainerClick($event)"
      (keydown.space)="onContainerClick($event)"
      tabindex="0"
      role="button">
      <div class="flex items-center gap-2 border-b border-base-content/5 bg-base-200/50 p-2 px-3">
        <app-icon iconCode="event" class="text-xs text-primary" />
        <span class="text-[10px] font-bold tracking-widest text-base-content/60 uppercase">
          {{ fieldLabel() }}
        </span>
      </div>

      <div class="p-3">
        <app-date-picker
          #datePicker
          class="w-full"
          [value]="selectedDate"
          (valueChange)="onDateChanged($event)" />
      </div>

      <div class="flex items-center justify-between border-t border-base-content/5 p-2 px-3">
        <button
          type="button"
          class="btn h-8 min-h-0 px-2 text-[10px] font-medium text-base-content/40 btn-ghost btn-xs hover:bg-base-content/5"
          (click)="onCancel()">
          Cancel
        </button>

        @if (selectedDate) {
          <button
            type="button"
            class="btn h-8 min-h-0 px-2 text-[10px] font-bold text-error/80 btn-ghost btn-xs hover:bg-error/10 hover:text-error"
            (click)="onClear()">
            <app-icon iconCode="delete" class="text-[12px]" />
            <span>Clear Date</span>
          </button>
        }
      </div>
    </div>
  `,
  host: {
    class: 'block',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskDueDateEditor implements ICellEditorAngularComp {
  private params?: { fieldLabel?: string; stopEditing?: (cancel?: boolean) => void };
  protected selectedDate = '';
  protected readonly fieldLabel = signal('Due Date');

  private readonly datePicker = viewChild<DatePicker>('datePicker');

  agInit(params: {
    fieldLabel?: string;
    value: unknown;
    stopEditing?: (cancel?: boolean) => void;
  }): void {
    this.params = params;
    this.fieldLabel.set(params.fieldLabel?.trim() || 'Due Date');
    this.selectedDate = this.normalizeDateOnlyString(params.value);
  }

  getValue(): string {
    return this.selectedDate;
  }

  isPopup(): boolean {
    return true;
  }

  afterGuiAttached(): void {
    const picker = this.datePicker();
    if (picker) {
      picker.showPicker();
    }
  }

  protected onContainerClick(event: Event) {
    const target = event.target as HTMLElement;
    if (target.closest('button')) {
      return;
    }
    this.datePicker()?.showPicker();
  }

  refresh(params: {
    fieldLabel?: string;
    value: unknown;
    stopEditing?: (cancel?: boolean) => void;
  }): boolean {
    this.agInit(params);
    return true;
  }

  protected onDateChanged(value: string) {
    this.selectedDate = value;
    setTimeout(() => {
      this.params?.stopEditing?.();
    }, 0);
  }

  protected onClear() {
    this.selectedDate = '';
    setTimeout(() => {
      this.params?.stopEditing?.();
    }, 0);
  }

  protected onCancel() {
    this.params?.stopEditing?.(true);
  }

  private normalizeDateOnlyString(value: unknown): string {
    return normalizeDateOnlyString(value);
  }
}

@Component({
  selector: 'app-task-custom-employee-editor',
  imports: [CommonModule, Icon, SingleUserPicker],
  template: `
    <div
      class="flex min-w-[280px] flex-col overflow-visible rounded-xl border border-base-content/10 bg-base-100 shadow-2xl">
      <div class="flex items-center gap-2 border-b border-base-content/5 bg-base-200/50 p-2 px-3">
        <app-icon iconCode="person_search" class="text-xs text-primary" />
        <span class="text-[10px] font-bold tracking-widest text-base-content/60 uppercase">
          {{ fieldLabel() }}
        </span>
      </div>

      <div class="p-3">
        <app-single-user-picker
          [value]="isSearching() ? null : selectedUser()"
          [placeholder]="'Search employee...'"
          (cleared)="onBeginSearch()"
          (userSelected)="onUserSelected($event)" />
      </div>

      <div class="flex items-center justify-between border-t border-base-content/5 p-2 px-3">
        <button
          type="button"
          class="btn h-8 min-h-0 px-2 text-[10px] font-medium text-base-content/40 btn-ghost btn-xs hover:bg-base-content/5"
          (click)="onCancel()">
          Cancel
        </button>

        <div class="flex items-center gap-2">
          @if (selectedUser() && !isSearching()) {
            <button
              type="button"
              class="btn h-8 min-h-0 px-2 text-[10px] font-medium text-base-content/50 btn-ghost btn-xs hover:bg-base-content/5"
              (click)="onBeginSearch()">
              Change
            </button>
            <button
              type="button"
              class="btn h-8 min-h-0 px-2 text-[10px] font-bold text-error/80 btn-ghost btn-xs hover:bg-error/10 hover:text-error"
              (click)="onClear()">
              <app-icon iconCode="delete" class="text-[12px]" />
              <span>Clear</span>
            </button>
          }
        </div>
      </div>
    </div>
  `,
  host: {
    class: 'block',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskCustomEmployeeEditor implements ICellEditorAngularComp {
  private params?: {
    customFieldDefinitionId?: number;
    data?: Task;
    fieldLabel?: string;
    stopEditing?: (cancel?: boolean) => void;
  };
  protected readonly fieldLabel = signal('Employee');
  protected readonly isSearching = signal(false);
  protected readonly selectedUser = signal<UserInfo | null>(null);

  agInit(params: {
    customFieldDefinitionId?: number;
    data?: Task;
    fieldLabel?: string;
    stopEditing?: (cancel?: boolean) => void;
  }): void {
    this.params = params;
    this.fieldLabel.set(params.fieldLabel?.trim() || 'Employee');
    this.isSearching.set(false);
    const customFieldDefinitionId = params.customFieldDefinitionId;
    const selectedUser =
      customFieldDefinitionId && params.data
        ? (params.data.customFieldValues?.find(
            (field) => field.customFieldDefinitionId === customFieldDefinitionId,
          )?.employeeValue ?? null)
        : null;
    this.selectedUser.set(selectedUser);
  }

  getValue(): UserInfo | null {
    return this.selectedUser();
  }

  isPopup(): boolean {
    return true;
  }

  refresh(params: {
    customFieldDefinitionId?: number;
    data?: Task;
    fieldLabel?: string;
    stopEditing?: (cancel?: boolean) => void;
  }): boolean {
    this.agInit(params);
    return true;
  }

  protected onBeginSearch() {
    this.isSearching.set(true);
  }

  protected onUserSelected(user: UserSearchResult) {
    this.selectedUser.set({
      id: user.id,
      email: user.email,
      displayName: user.displayName,
      department: user.department,
      jobTitle: user.jobTitle,
      officeLocation: user.officeLocation,
      photoUrl: user.photoUrl,
    });
    this.isSearching.set(false);
    setTimeout(() => {
      this.params?.stopEditing?.();
    }, 0);
  }

  protected onClear() {
    this.selectedUser.set(null);
    this.isSearching.set(false);
    setTimeout(() => {
      this.params?.stopEditing?.();
    }, 0);
  }

  protected onCancel() {
    this.params?.stopEditing?.(true);
  }
}
