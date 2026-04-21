import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { CustomFieldDefinition } from '../../viewmodels/custom-field';
import { StatusDefinition, Task } from '../../viewmodels/task';
import { TaskListColumnViewModel } from '../../viewmodels/task-list-column';
import { TaskAssigneeOptionRenderer } from '../task-assignee-option-renderer/task-assignee-option-renderer';
import { TaskPriorityRenderer } from '../task-priority-renderer/task-priority-renderer';
import { TaskStatusRenderer } from '../task-status-renderer/task-status-renderer';
import { TaskCustomEmployeeEditor, TaskDueDateEditor, TaskList } from './task-list';

describe('TaskList', () => {
  let component: TaskList;
  let fixture: ComponentFixture<TaskList>;

  const mockTasks: Task[] = [
    {
      id: 1,
      title: 'Task 1',
      status: 'To Do',
      projectId: 1,
      priority: 'High',
      dueDate: new Date().toISOString(),
      assignees: [],
      tags: [],
      owner: {
        id: 'user-1',
        email: 'test@example.com',
        displayName: 'Test User',
      },
      createdUtc: Date.now(),
      createdBy: 'Test User',
      customFieldValues: [],
    } as Task,
  ];

  const columns: TaskListColumnViewModel[] = [
    {
      columnKey: 'system:Title',
      label: 'Title',
      columnType: 'System',
      isVisible: true,
      sortOrder: 0,
    },
  ];

  const statusColumn: TaskListColumnViewModel = {
    columnKey: 'system:Status',
    label: 'Status',
    columnType: 'System',
    isVisible: true,
    sortOrder: 0,
  };

  const projectStatuses: StatusDefinition[] = [
    { id: 1, name: 'To Do', color: '#64748b', sortOrder: 0, isSystem: true },
    { id: 2, name: 'In Progress', color: '#3b82f6', sortOrder: 1, isSystem: false },
  ];

  const fallbackStatuses: StatusDefinition[] = [
    { id: 1, name: 'To Do', color: '#64748b', sortOrder: 0, isSystem: true },
    { id: 2, name: 'Completed', color: '#22c55e', sortOrder: 2, isSystem: true },
    { id: 3, name: 'In Progress', color: '#3b82f6', sortOrder: 1, isSystem: false },
  ];

  const customFieldDefinitions: CustomFieldDefinition[] = [
    {
      createdBy: 'Test User',
      createdUtc: Date.now(),
      displayOrder: 0,
      fieldType: 'Date',
      id: 1,
      isRequired: true,
      label: 'Start Date',
      options: [],
      projectId: 1,
    },
    {
      createdBy: 'Test User',
      createdUtc: Date.now(),
      displayOrder: 1,
      fieldType: 'Employee',
      id: 2,
      isRequired: false,
      label: 'Assistant',
      options: [],
      projectId: 1,
    },
  ];

  beforeEach(async () => {
    if (typeof HTMLElement.prototype.scrollTo !== 'function') {
      HTMLElement.prototype.scrollTo = vi.fn();
    }

    await TestBed.configureTestingModule({
      imports: [TaskList],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskList);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('tasks', mockTasks);
    fixture.componentRef.setInput('visibleColumns', columns);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should stop editing when cell loses focus', () => {
    expect(component['gridOptions'].stopEditingWhenCellsLoseFocus).toBe(true);
  });

  it('should format cell correctly', () => {
    const date = new Date('2026-01-16T12:00:00Z');
    const testTask: Task = { ...mockTasks[0], dueDate: date.toISOString() };
    const formatted = component['formatCell'](testTask, 'system:DueDate');
    expect(formatted).toBe(date.toLocaleDateString());
  });

  describe('valueFormatter', () => {
    it('should not format Description as a date even if it looks like one', () => {
      fixture.componentRef.setInput('visibleColumns', [
        {
          columnKey: 'system:Description',
          label: 'Description',
          columnType: 'System',
          isVisible: true,
          sortOrder: 0,
        },
      ]);
      fixture.detectChanges();

      const defs = component['columnDefs']();
      const descColumn = defs.find((d) => d.colId === 'system:Description');
      const formatter = descColumn?.valueFormatter as (params: { value: string }) => string;

      expect(formatter({ value: '2026-01-01' })).toBe('2026-01-01');
      expect(formatter({ value: 'task description' })).toBe('task description');
    });

    it('should format YYYY-MM-DD strings as dates for due date columns', () => {
      fixture.componentRef.setInput('visibleColumns', [
        {
          columnKey: 'system:DueDate',
          label: 'Due Date',
          columnType: 'System',
          isVisible: true,
          sortOrder: 0,
        },
      ]);
      fixture.detectChanges();

      const defs = component['columnDefs']();
      const dueDateColumn = defs.find((d) => d.colId === 'system:DueDate');
      const formatter = dueDateColumn?.valueFormatter as (params: { value: string }) => string;

      const dateStr = '2026-01-16';
      const expected = new Date('2026-01-16T12:00:00Z').toLocaleDateString();
      expect(formatter({ value: dateStr })).toBe(expected);
    });

    it('should mark overdue due dates with the Atwell red class', () => {
      fixture.componentRef.setInput('visibleColumns', [
        {
          columnKey: 'system:DueDate',
          label: 'Due Date',
          columnType: 'System',
          isVisible: true,
          sortOrder: 0,
        },
      ]);
      fixture.detectChanges();

      const defs = component['columnDefs']();
      const dueDateColumn = defs.find((d) => d.colId === 'system:DueDate');
      const cellClass = dueDateColumn?.cellClass as (params: { data: Task }) => string;

      expect(
        cellClass({
          data: { ...mockTasks[0], dueDate: '2000-01-01T12:00:00Z' },
        }),
      ).toContain('task-tracker-overdue-date');
    });

    it('should return original string for non-date columns', () => {
      fixture.componentRef.setInput('visibleColumns', [
        {
          columnKey: 'system:Project',
          label: 'Project',
          columnType: 'System',
          isVisible: true,
          sortOrder: 0,
        },
      ]);
      fixture.detectChanges();

      const defs = component['columnDefs']();
      const projectColumn = defs.find((d) => d.colId === 'system:Project');
      const formatter = projectColumn?.valueFormatter as (params: { value: string }) => string;

      expect(formatter({ value: 'HAL 9000' })).toBe('HAL 9000');
      expect(formatter({ value: '2026-01-01' })).toBe('2026-01-01');
    });
  });

  it('should compute column definitions', () => {
    const defs = component['columnDefs']();
    // Title is excluded from columnDefs as it is in autoGroupColumnDef
    expect(defs.length).toBeGreaterThan(0);
    expect(component['gridOptions'].autoGroupColumnDef?.headerName).toBe('Task');
  });

  it('should return undefined from valueGetter when row data is missing', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'system:Project',
        label: 'Project',
        columnType: 'System',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const projectColumn = defs.find((d) => d.colId === 'system:Project');
    const valueGetter = projectColumn?.valueGetter as (params: { data?: Task }) => unknown;

    expect(valueGetter({ data: undefined })).toBeUndefined();
  });

  it('should return Date objects for Date custom field values', () => {
    const value = component['getSortableValue'](
      {
        ...mockTasks[0],
        customFieldValues: [
          {
            customFieldDefinitionId: 44,
            dateValue: '2026-05-04',
          },
        ],
      },
      'custom:44',
    );

    expect(value).toBeInstanceOf(Date);
    expect((value as Date).toISOString()).toBe('2026-05-04T12:00:00.000Z');
  });

  it('should return employee display names for Employee custom field values', () => {
    const value = component['getSortableValue'](
      {
        ...mockTasks[0],
        customFieldValues: [
          {
            customFieldDefinitionId: 45,
            employeeValue: {
              id: 'employee-1',
              email: 'employee@atwell.com',
              displayName: 'Employee User',
            },
          },
        ],
      },
      'custom:45',
    );

    expect(value).toBe('Employee User');
  });

  it('should enable due date editor on editable Date custom field columns', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'custom:1',
        label: 'Start Date',
        columnType: 'Custom',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput('customFieldDefinitions', customFieldDefinitions);
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const startDateColumn = defs.find((d) => d.colId === 'custom:1');

    expect(
      (startDateColumn?.editable as (params: { data: Task }) => boolean)({ data: mockTasks[0] }),
    ).toBe(true);
    expect(startDateColumn?.singleClickEdit).toBe(true);
    expect(startDateColumn?.cellEditor).toBe(TaskDueDateEditor);
    expect(startDateColumn?.cellEditorPopup).toBe(true);
    expect(startDateColumn?.cellEditorParams).toEqual({ fieldLabel: 'Start Date' });
  });

  it('should enable employee editor on editable Employee custom field columns', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'custom:2',
        label: 'Assistant',
        columnType: 'Custom',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput('customFieldDefinitions', customFieldDefinitions);
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const assistantColumn = defs.find((d) => d.colId === 'custom:2');

    expect(
      (assistantColumn?.editable as (params: { data: Task }) => boolean)({ data: mockTasks[0] }),
    ).toBe(true);
    expect(assistantColumn?.singleClickEdit).toBe(true);
    expect(assistantColumn?.cellEditor).toBe(TaskCustomEmployeeEditor);
    expect(assistantColumn?.cellEditorPopup).toBe(true);
    expect(assistantColumn?.cellEditorParams).toEqual({
      customFieldDefinitionId: 2,
      fieldLabel: 'Assistant',
    });
  });

  it('should enable rich select editor on status column', () => {
    fixture.componentRef.setInput('visibleColumns', [statusColumn]);
    fixture.componentRef.setInput('statusDefinitions', projectStatuses);
    fixture.componentRef.setInput('projectStatuses', new Map([[1, projectStatuses]]));
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const statusColumnDef = defs.find((d) => `${d.field ?? ''}` === 'system:Status');

    expect(
      (statusColumnDef?.editable as (params: { data: Task }) => boolean)({ data: mockTasks[0] }),
    ).toBe(true);
    expect(statusColumnDef?.singleClickEdit).toBe(true);
    expect(statusColumnDef?.cellEditor).toBe('agRichSelectCellEditor');
    const editorParams = statusColumnDef?.cellEditorParams as {
      values: (params: unknown) => string[];
    };
    expect(editorParams.values({ data: mockTasks[0] })).toEqual(['To Do', 'In Progress']);
    expect((statusColumnDef?.cellEditorParams as { cellRenderer: unknown }).cellRenderer).toBe(
      TaskStatusRenderer,
    );
  });

  it('should use statusDefinitions when a project task has no project status map entry', () => {
    fixture.componentRef.setInput('visibleColumns', [statusColumn]);
    fixture.componentRef.setInput('statusDefinitions', fallbackStatuses);
    fixture.componentRef.setInput('projectStatuses', new Map());
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const statusColumnDef = defs.find((d) => `${d.field ?? ''}` === 'system:Status');
    const editorParams = statusColumnDef?.cellEditorParams as {
      values: (params: { data: Task }) => string[];
    };

    expect(editorParams.values({ data: mockTasks[0] })).toEqual([
      'To Do',
      'In Progress',
      'Completed',
    ]);
  });

  it('should fall back to unique task statuses when no configured statuses are available', () => {
    fixture.componentRef.setInput('visibleColumns', [statusColumn]);
    fixture.componentRef.setInput('tasks', [
      mockTasks[0],
      {
        ...mockTasks[0],
        id: 2,
        status: 'Blocked',
      },
      {
        ...mockTasks[0],
        id: 3,
        status: 'Completed',
      },
    ]);
    fixture.componentRef.setInput('statusDefinitions', []);
    fixture.componentRef.setInput('projectStatuses', new Map());
    fixture.detectChanges();

    expect(component['statusOptions']()).toEqual(['To Do', 'Blocked', 'Completed']);
  });

  it('should append the current task status when configured statuses do not include it', () => {
    fixture.componentRef.setInput('visibleColumns', [statusColumn]);
    fixture.componentRef.setInput('tasks', [
      {
        ...mockTasks[0],
        status: 'Blocked',
      },
    ]);
    fixture.componentRef.setInput('statusDefinitions', projectStatuses);
    fixture.componentRef.setInput('projectStatuses', new Map([[1, projectStatuses]]));
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const statusColumnDef = defs.find((d) => `${d.field ?? ''}` === 'system:Status');
    const editorParams = statusColumnDef?.cellEditorParams as {
      values: (params: { data: Task }) => string[];
    };

    expect(editorParams.values({ data: component.tasks()[0] })).toEqual([
      'To Do',
      'In Progress',
      'Blocked',
    ]);
  });

  it('should emit status changed when status cell value changes', () => {
    const emit = vi.fn();
    component.statusChanged.subscribe(emit);

    component['onCellValueChanged']({
      column: { getColId: () => 'system:Status' },
      data: mockTasks[0],
      newValue: 'In Progress',
      oldValue: 'To Do',
    } as never);

    expect(emit).toHaveBeenCalledWith({ taskId: 1, newStatus: 'In Progress' });
  });

  it('should emit edit when auto-group row click has no event data but node key matches a task id', () => {
    const emit = vi.fn();
    component.edit.subscribe(emit);

    component['onCellClicked']({
      data: undefined,
      node: { key: '1' },
      column: { getColId: () => 'ag-Grid-AutoColumn' },
      rowIndex: 0,
    } as never);

    expect(emit).toHaveBeenCalledWith(mockTasks[0]);
  });

  it('should emit edit when auto-group row click resolves task from node data', () => {
    const emit = vi.fn();
    component.edit.subscribe(emit);

    component['onCellClicked']({
      data: undefined,
      node: { data: mockTasks[0], key: '0' },
      column: { getColId: () => 'ag-Grid-AutoColumn' },
      rowIndex: 0,
    } as never);

    expect(emit).toHaveBeenCalledWith(mockTasks[0]);
  });

  it('should emit edit when auto-group row click resolves task from displayed row index', () => {
    const emit = vi.fn();
    component.edit.subscribe(emit);
    component['gridApi'] = {
      getDisplayedRowAtIndex: vi.fn().mockReturnValue({ data: mockTasks[0] }),
    } as never;

    component['onCellClicked']({
      data: undefined,
      node: { key: '0' },
      rowIndex: 0,
      column: { getColId: () => 'ag-Grid-AutoColumn' },
    } as never);

    expect(emit).toHaveBeenCalledWith(mockTasks[0]);
  });

  it('should not emit edit on row click for auto-group column', () => {
    const emit = vi.fn();
    component.edit.subscribe(emit);
    const cell = document.createElement('div');
    cell.className = 'ag-cell';
    cell.setAttribute('col-id', 'ag-Grid-AutoColumn');
    const target = document.createElement('span');
    cell.appendChild(target);

    component['onRowClicked']({
      data: mockTasks[0],
      event: { target },
      rowIndex: 0,
    } as never);

    expect(emit).not.toHaveBeenCalled();
  });

  it('should not emit edit on row click for editable columns', () => {
    const emit = vi.fn();
    component.edit.subscribe(emit);
    const cell = document.createElement('div');
    cell.className = 'ag-cell';
    cell.setAttribute('col-id', 'system:Status');
    const target = document.createElement('span');
    cell.appendChild(target);

    component['onRowClicked']({
      data: mockTasks[0],
      event: { target },
      rowIndex: 0,
    } as never);

    expect(emit).not.toHaveBeenCalled();
  });

  it('should enable rich select editor on priority column', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'system:Priority',
        label: 'Priority',
        columnType: 'System',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const priorityColumn = defs.find((d) => `${d.field ?? ''}` === 'system:Priority');

    expect(
      (priorityColumn?.editable as (params: { data: Task }) => boolean)({ data: mockTasks[0] }),
    ).toBe(true);
    expect(priorityColumn?.singleClickEdit).toBe(true);
    expect(priorityColumn?.cellEditor).toBe('agRichSelectCellEditor');
    expect((priorityColumn?.cellEditorParams as { values: string[] }).values).toEqual([
      'Low',
      'Medium',
      'High',
    ]);
    expect((priorityColumn?.cellEditorParams as { cellRenderer: unknown }).cellRenderer).toBe(
      TaskPriorityRenderer,
    );
  });

  it('should emit priority changed when priority cell value changes', () => {
    const emit = vi.fn();
    component.priorityChanged.subscribe(emit);

    component['onCellValueChanged']({
      column: { getColId: () => 'system:Priority' },
      data: mockTasks[0],
      newValue: 'Low',
      oldValue: 'High',
    } as never);

    expect(emit).toHaveBeenCalledWith({ taskId: 1, newPriority: 'Low' });
  });

  it('should enable rich select editor on assigned to column', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'system:AssignedTo',
        label: 'Assigned To',
        columnType: 'System',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput('assigneeOptions', [
      {
        id: 'u-1',
        email: 'alex@example.com',
        displayName: 'Alex Nguyen',
      },
    ]);
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const assignedToColumn = defs.find((d) => `${d.field ?? ''}` === 'system:AssignedTo');

    expect(
      (assignedToColumn?.editable as (params: { data: Task }) => boolean)({ data: mockTasks[0] }),
    ).toBe(true);
    expect(assignedToColumn?.singleClickEdit).toBe(true);
    expect(assignedToColumn?.cellEditor).toBe('agRichSelectCellEditor');
    const editorParams = assignedToColumn?.cellEditorParams as {
      values: (params: unknown) => string[];
    };
    expect(editorParams.values({ data: mockTasks[0] })).toEqual([
      '__unassigned__',
      'alex@example.com',
    ]);
    expect((assignedToColumn?.cellEditorParams as { cellRenderer: unknown }).cellRenderer).toBe(
      TaskAssigneeOptionRenderer,
    );
  });

  it('should limit assigned to editor values to project assignee options for the task project', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'system:AssignedTo',
        label: 'Assigned To',
        columnType: 'System',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput('assigneeOptions', [
      {
        id: 'u-1',
        email: 'outside@example.com',
        displayName: 'Outside User',
      },
    ]);
    fixture.componentRef.setInput(
      'projectAssigneeOptions',
      new Map([
        [
          1,
          [
            {
              id: 'u-2',
              email: 'project-member@example.com',
              displayName: 'Project Member',
            },
          ],
        ],
      ]),
    );
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const assignedToColumn = defs.find((d) => `${d.field ?? ''}` === 'system:AssignedTo');
    const editorParams = assignedToColumn?.cellEditorParams as {
      values: (params: { data: Task }) => string[];
    };

    expect(editorParams.values({ data: mockTasks[0] })).toEqual([
      '__unassigned__',
      'project-member@example.com',
    ]);
  });

  it('should exclude already assigned project members from assigned to editor values', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'system:AssignedTo',
        label: 'Assigned To',
        columnType: 'System',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput(
      'projectAssigneeOptions',
      new Map([
        [
          1,
          [
            {
              id: 'u-1',
              email: 'assigned@example.com',
              displayName: 'Assigned User',
            },
            {
              id: 'u-2',
              email: 'available@example.com',
              displayName: 'Available User',
            },
          ],
        ],
      ]),
    );
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const assignedToColumn = defs.find((d) => `${d.field ?? ''}` === 'system:AssignedTo');
    const editorParams = assignedToColumn?.cellEditorParams as {
      values: (params: { data: Task }) => string[];
    };

    expect(
      editorParams.values({
        data: {
          ...mockTasks[0],
          assignees: [
            {
              id: 1,
              createdUtc: 0,
              user: {
                id: 'u-1',
                email: 'assigned@example.com',
                displayName: 'Assigned User',
              },
            },
          ],
        },
      }),
    ).toEqual(['__unassigned__', 'available@example.com']);
  });

  it('should disable assigned to editor for sub-tasks when sub-task assignee overrides are off', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'system:AssignedTo',
        label: 'Assigned To',
        columnType: 'System',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput('projectSubTaskAssigneesEnabled', new Map([[1, false]]));
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const assignedToColumn = defs.find((d) => `${d.field ?? ''}` === 'system:AssignedTo');
    const subTask = { ...mockTasks[0], parentTaskId: 999 };

    expect(
      (assignedToColumn?.editable as (params: { data: Task }) => boolean)({ data: subTask }),
    ).toBe(false);
  });

  it('should allow assigned to editor for parent tasks when sub-task assignee overrides are off', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'system:AssignedTo',
        label: 'Assigned To',
        columnType: 'System',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput('projectSubTaskAssigneesEnabled', new Map([[1, false]]));
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const assignedToColumn = defs.find((d) => `${d.field ?? ''}` === 'system:AssignedTo');

    expect(
      (assignedToColumn?.editable as (params: { data: Task }) => boolean)({ data: mockTasks[0] }),
    ).toBe(true);
  });

  it('should emit assignee changed when assigned to cell value changes', () => {
    const emit = vi.fn();
    component.assigneesChanged.subscribe(emit);
    fixture.componentRef.setInput('assigneeOptions', [
      {
        id: 'u-1',
        email: 'alex@example.com',
        displayName: 'Alex Nguyen',
      },
    ]);
    fixture.detectChanges();

    component['onCellValueChanged']({
      column: { getColId: () => 'system:AssignedTo' },
      data: mockTasks[0],
      newValue: 'alex@example.com',
      oldValue: '__unassigned__',
    } as never);

    expect(emit).toHaveBeenCalledWith({
      taskId: 1,
      assignees: mockTasks[0].assignees,
    });
  });

  it('should emit null assignee when unassigning from assigned to cell', () => {
    const emit = vi.fn();
    component.assigneesChanged.subscribe(emit);

    component['onCellValueChanged']({
      column: { getColId: () => 'system:AssignedTo' },
      data: mockTasks[0],
      newValue: '__unassigned__',
      oldValue: 'alex@example.com',
    } as never);

    expect(emit).toHaveBeenCalledWith({
      taskId: 1,
      assignees: mockTasks[0].assignees,
    });
  });

  it('should update only the targeted Date custom field value in the valueSetter', () => {
    fixture.componentRef.setInput('visibleColumns', [
      {
        columnKey: 'custom:1',
        label: 'Start Date',
        columnType: 'Custom',
        isVisible: true,
        sortOrder: 0,
      },
    ]);
    fixture.componentRef.setInput('customFieldDefinitions', customFieldDefinitions);
    fixture.detectChanges();

    const defs = component['columnDefs']();
    const startDateColumn = defs.find((d) => d.colId === 'custom:1');
    const valueSetter = startDateColumn?.valueSetter as (params: {
      data: Task;
      newValue: string;
    }) => boolean;
    const task = {
      ...mockTasks[0],
      customFieldValues: [
        {
          customFieldDefinitionId: 1,
          dateValue: '2026-05-01',
          id: 11,
        },
        {
          customFieldDefinitionId: 2,
          employeeValue: {
            id: 'employee-1',
            email: 'employee1@atwell.com',
            displayName: 'Employee One',
          },
          id: 12,
        },
      ],
    };

    expect(
      valueSetter({
        data: task,
        newValue: '2026-05-03',
      }),
    ).toBe(true);
    expect(task.customFieldValues).toEqual([
      {
        customFieldDefinitionId: 1,
        dateValue: '2026-05-03',
        id: 11,
      },
      {
        customFieldDefinitionId: 2,
        employeeValue: {
          id: 'employee-1',
          email: 'employee1@atwell.com',
          displayName: 'Employee One',
        },
        id: 12,
      },
    ]);
  });

  it('should emit custom field values changed when a custom field cell value changes', () => {
    const emit = vi.fn();
    component.customFieldValuesChanged.subscribe(emit);
    fixture.componentRef.setInput('customFieldDefinitions', customFieldDefinitions);
    fixture.detectChanges();

    component['onCellValueChanged']({
      column: { getColId: () => 'custom:2' },
      data: {
        ...mockTasks[0],
        customFieldValues: [
          {
            customFieldDefinitionId: 2,
            employeeValue: {
              id: 'employee-2',
              email: 'employee2@atwell.com',
              displayName: 'Employee Two',
            },
          },
        ],
      },
      newValue: 'Employee Two',
      oldValue: 'Employee One',
    } as never);

    expect(emit).toHaveBeenCalledWith({
      taskId: 1,
      customFieldValues: [
        {
          customFieldDefinitionId: 2,
          employeeValue: {
            id: 'employee-2',
            email: 'employee2@atwell.com',
            displayName: 'Employee Two',
          },
        },
      ],
    });
  });

  it('should not emit edit when clicking status cell', () => {
    const editEmit = vi.fn();
    component.edit.subscribe(editEmit);
    const startEditingCell = vi.fn();
    component['gridApi'] = {
      startEditingCell,
    } as never;

    component['onCellClicked']({
      colDef: { field: 'system:Status' },
      column: { getColId: () => 'system:Status' },
      data: mockTasks[0],
      rowIndex: 0,
    } as never);

    expect(editEmit).not.toHaveBeenCalled();
    expect(startEditingCell).toHaveBeenCalled();
  });

  it('should not emit edit when row click follows a status cell edit click', () => {
    const editEmit = vi.fn();
    component.edit.subscribe(editEmit);
    const startEditingCell = vi.fn();
    component['gridApi'] = {
      startEditingCell,
    } as never;

    component['onCellClicked']({
      column: { getColId: () => 'system:Status' },
      data: mockTasks[0],
      rowIndex: 0,
    } as never);

    component['onRowClicked']({
      data: mockTasks[0],
      event: { target: document.createTextNode('In Progress') },
      rowIndex: 0,
    } as never);

    expect(startEditingCell).toHaveBeenCalled();
    expect(editEmit).not.toHaveBeenCalled();
  });

  it('should not emit edit when clicking priority cell', () => {
    const editEmit = vi.fn();
    component.edit.subscribe(editEmit);
    const startEditingCell = vi.fn();
    component['gridApi'] = {
      startEditingCell,
    } as never;

    component['onCellClicked']({
      colDef: { field: 'system:Priority' },
      column: { getColId: () => 'system:Priority' },
      data: mockTasks[0],
      rowIndex: 0,
    } as never);

    expect(editEmit).not.toHaveBeenCalled();
    expect(startEditingCell).toHaveBeenCalled();
  });

  it('should not emit edit when clicking assigned to cell', () => {
    const editEmit = vi.fn();
    component.edit.subscribe(editEmit);
    const startEditingCell = vi.fn();
    component['gridApi'] = {
      startEditingCell,
    } as never;

    component['onCellClicked']({
      colDef: { field: 'system:AssignedTo' },
      column: { getColId: () => 'system:AssignedTo' },
      data: mockTasks[0],
      rowIndex: 0,
    } as never);

    expect(editEmit).not.toHaveBeenCalled();
    expect(startEditingCell).toHaveBeenCalled();
  });

  it('should not open assigned to editor for personal tasks', () => {
    const editEmit = vi.fn();
    component.edit.subscribe(editEmit);
    const startEditingCell = vi.fn();
    component['gridApi'] = {
      startEditingCell,
    } as never;

    component['onCellClicked']({
      colDef: { field: 'system:AssignedTo' },
      column: { getColId: () => 'system:AssignedTo' },
      data: { ...mockTasks[0], projectId: undefined },
      rowIndex: 0,
    } as never);

    expect(startEditingCell).not.toHaveBeenCalled();
    expect(editEmit).toHaveBeenCalled();
  });

  it('should not open assigned to editor for sub-tasks when sub-task assignee overrides are off', () => {
    fixture.componentRef.setInput('projectSubTaskAssigneesEnabled', new Map([[1, false]]));
    fixture.detectChanges();
    const editEmit = vi.fn();
    component.edit.subscribe(editEmit);
    const startEditingCell = vi.fn();
    component['gridApi'] = {
      startEditingCell,
    } as never;

    component['onCellClicked']({
      colDef: { field: 'system:AssignedTo' },
      column: { getColId: () => 'system:AssignedTo' },
      data: { ...mockTasks[0], parentTaskId: 999 },
      rowIndex: 0,
    } as never);

    expect(startEditingCell).not.toHaveBeenCalled();
    expect(editEmit).toHaveBeenCalled();
  });

  it('should refresh grid row data when tasks input changes', () => {
    const setGridOption = vi.fn();
    component['gridApi'] = {
      setGridOption,
      forEachNodeAfterFilterAndSort: vi.fn(),
      getRowNode: vi.fn(),
      ensureIndexVisible: vi.fn(),
      refreshCells: vi.fn(),
      redrawRows: vi.fn(),
    } as never;

    const updatedTasks = [{ ...mockTasks[0], title: 'Task 1 Updated' }];
    fixture.componentRef.setInput('tasks', updatedTasks);
    fixture.detectChanges();

    expect(setGridOption).toHaveBeenCalledWith('rowData', updatedTasks);
  });

  it('should allow dropping a subtask only within the same parent', () => {
    const canDrop = component['gridOptions'].isRowValidDropPosition;

    expect(
      canDrop?.({
        position: 'below',
        source: { data: { parentTaskId: 100 } },
        overNode: { data: { parentTaskId: 100 } },
      } as never),
    ).toBe(true);

    expect(
      canDrop?.({
        position: 'below',
        source: { data: { parentTaskId: 100 } },
        overNode: { data: { parentTaskId: null } },
      } as never),
    ).toBe(false);
  });

  it('should disallow dropping inside another task', () => {
    const canDrop = component['gridOptions'].isRowValidDropPosition;

    expect(
      canDrop?.({
        position: 'inside',
        source: { data: { parentTaskId: 100 } },
        overNode: { data: { parentTaskId: null } },
      } as never),
    ).toBe(false);
  });

  it('should emit reorder payload for sibling tasks only', () => {
    const emit = vi.fn();
    component.taskReordered.subscribe(emit);

    component['gridApi'] = {
      forEachNodeAfterFilterAndSort: (callback: (node: { data?: Task }) => void) => {
        callback({ data: { ...mockTasks[0], id: 1, parentTaskId: null } as Task });
        callback({ data: { ...mockTasks[0], id: 2, parentTaskId: 10 } as Task });
        callback({ data: { ...mockTasks[0], id: 3, parentTaskId: 10 } as Task });
        callback({ data: { ...mockTasks[0], id: 4, parentTaskId: null } as Task });
      },
    } as never;

    component['onRowDragEnd']({
      overIndex: 1,
      overNode: { data: { ...mockTasks[0], id: 3, parentTaskId: 10 } as Task },
      node: { data: { ...mockTasks[0], id: 2, parentTaskId: 10 } as Task },
    } as never);

    expect(emit).toHaveBeenCalledWith({
      movedTaskId: 2,
      taskOrders: [
        { taskId: 2, orderIndex: 0 },
        { taskId: 3, orderIndex: 1 },
      ],
    });
  });

  it('should focus and select a specific task row by id', () => {
    const setSelected = vi.fn();
    const ensureIndexVisible = vi.fn();
    component['gridApi'] = {
      getRowNode: vi.fn().mockReturnValue({ rowIndex: 3, setSelected }),
      ensureIndexVisible,
    } as never;

    component.focusTaskById(1);

    expect(component['focusedTaskId']()).toBe(1);
    expect(setSelected).toHaveBeenCalledWith(true);
    expect(ensureIndexVisible).toHaveBeenCalledWith(3);
  });
});
