import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ToastService } from 'app/components/toast/toast.service';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { TaskService } from '../../services/task-service';
import { StatusDefinition, Task } from '../../viewmodels/task';
import { TaskEditorDraftStore } from './task-editor-draft-store';
import { TaskForm, TaskFormDraft } from './task-form';

describe('TaskForm', () => {
  let component: TaskForm;
  let fixture: ComponentFixture<TaskForm>;
  let taskEditorDraftStore: TaskEditorDraftStore;
  let store: {
    projects: ReturnType<typeof signal>;
    tasks: ReturnType<typeof signal>;
    projectCustomFields: ReturnType<typeof signal>;
    personalCustomFields: ReturnType<typeof signal>;
    projectStatuses: ReturnType<typeof signal>;
    personalStatuses: ReturnType<typeof signal>;
    myTags: ReturnType<typeof signal>;
    loadProjectStatuses: ReturnType<typeof vi.fn>;
    loadProjectCustomFields: ReturnType<typeof vi.fn>;
    loadPersonalStatuses: ReturnType<typeof vi.fn>;
    loadPersonalCustomFields: ReturnType<typeof vi.fn>;
    loadMyTags: ReturnType<typeof vi.fn>;
    createTag: ReturnType<typeof vi.fn>;
    updateTag: ReturnType<typeof vi.fn>;
    deleteTag: ReturnType<typeof vi.fn>;
    updateTask: ReturnType<typeof vi.fn>;
    addCustomFieldOption: ReturnType<typeof vi.fn>;
    addProjectMember: ReturnType<typeof vi.fn>;
  };
  let toastService: {
    success: ReturnType<typeof vi.fn>;
    error: ReturnType<typeof vi.fn>;
  };

  const createExistingTask = (overrides: Partial<Task> = {}): Task =>
    ({
      id: 25,
      title: 'Existing task',
      status: 'To Do',
      priority: 'Medium',
      projectId: 5,
      dueDate: null,
      requestor: null,
      requestorEmail: null,
      assignees: [],
      tags: [],
      owner: {
        id: 'owner-1',
        email: 'owner@example.com',
        displayName: 'Owner User',
      },
      createdUtc: Date.now(),
      createdBy: 'Owner User',
      customFieldValues: [],
      subTasks: [],
      ...overrides,
    }) as Task;

  const createParentTask = (): Task =>
    ({
      id: 10,
      title: 'Parent task',
      status: 'To Do',
      priority: 'Medium',
      projectId: 5,
      dueDate: null,
      assignees: [],
      tags: [],
      owner: {
        id: 'owner-1',
        email: 'owner@example.com',
        displayName: 'Owner User',
      },
      createdUtc: Date.now(),
      createdBy: 'Owner User',
      customFieldValues: [],
      subTasks: [
        {
          id: 11,
          title: 'Incomplete sub-task',
          status: 'To Do',
          priority: 'Low',
          assignees: [],
        },
      ],
    }) as Task;

  beforeEach(async () => {
    store = {
      projects: signal([]),
      tasks: signal([]),
      projectCustomFields: signal(new Map()),
      personalCustomFields: signal([]),
      projectStatuses: signal(new Map()),
      personalStatuses: signal<StatusDefinition[]>([
        {
          id: 1,
          name: 'To Do',
          color: '#64748b',
          sortOrder: 0,
          isSystem: true,
        },
        {
          id: 2,
          name: 'Completed',
          color: '#22c55e',
          sortOrder: 1,
          isSystem: true,
        },
      ]),
      myTags: signal([]),
      loadProjectStatuses: vi.fn(),
      loadProjectCustomFields: vi.fn(),
      loadPersonalStatuses: vi.fn(),
      loadPersonalCustomFields: vi.fn(),
      loadMyTags: vi.fn(),
      createTag: vi.fn(() => of({ id: 1, name: 'tag', color: '#000' })),
      updateTag: vi.fn(() => of({ id: 1, name: 'tag', color: '#000' })),
      deleteTag: vi.fn(() => of(void 0)),
      updateTask: vi.fn(() => of(createExistingTask())),
      addCustomFieldOption: vi.fn(() => of(void 0)),
      addProjectMember: vi.fn(() => of(void 0)),
    };
    toastService = {
      success: vi.fn(),
      error: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [TaskForm],
      providers: [
        provideZonelessChangeDetection(),
        TaskEditorDraftStore,
        { provide: TaskTrackerStore, useValue: store },
        { provide: TaskService, useValue: {} },
        { provide: ToastService, useValue: toastService },
      ],
    })
      .overrideComponent(TaskForm, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(TaskForm);
    component = fixture.componentInstance;
    taskEditorDraftStore = TestBed.inject(TaskEditorDraftStore);
  });

  it('should load personal tags when opened without a project', () => {
    fixture.detectChanges();

    expect(store.loadMyTags).toHaveBeenCalledOnce();
  });

  it('should hide the disabled controls in the description editor toolbar', () => {
    expect(component['descriptionToolbarConfig']).toEqual({
      textColor: false,
      textOpacity: false,
      fontSize: false,
      undo: false,
      redo: false,
    });
  });

  it('should flag the form due date as overdue when the task is not completed', () => {
    fixture.detectChanges();

    component['taskForm'].patchValue({
      dueDate: '2000-01-01',
      status: 'To Do',
    });

    expect(component['isDueDateOverdue']()).toBe(true);
  });

  it('should not flag the form due date as overdue when the task is completed', () => {
    fixture.detectChanges();

    component['taskForm'].patchValue({
      dueDate: '2000-01-01',
      status: 'Completed',
    });

    expect(component['isDueDateOverdue']()).toBe(false);
  });

  it('should block selecting Completed when the task has incomplete sub-tasks', () => {
    const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => undefined);
    fixture.componentRef.setInput('task', createParentTask());
    fixture.detectChanges();

    component['onStatusSelected']({
      id: 2,
      name: 'Completed',
      color: '#22c55e',
      sortOrder: 1,
      isSystem: true,
    });

    expect(alertSpy).toHaveBeenCalledOnce();
    expect(component['taskForm'].get('status')?.value).toBe('To Do');
  });

  it('should not submit Completed when the task has incomplete sub-tasks', () => {
    const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => undefined);
    const submittedSpy = vi.spyOn(component.submitted, 'emit');
    fixture.componentRef.setInput('task', createParentTask());
    fixture.detectChanges();
    component['taskForm'].patchValue({
      status: 'Completed',
      title: 'Parent task',
      projectId: 5,
    });

    component['onSubmit']();

    expect(alertSpy).toHaveBeenCalledOnce();
    expect(submittedSpy).not.toHaveBeenCalled();
  });

  it('should restore the provided draft without losing the original task baseline', () => {
    const task = createParentTask();
    const draft: TaskFormDraft = {
      title: 'Draft title',
      description: 'Draft description',
      dueDate: '2026-03-20',
      priority: 'High',
      projectId: 5,
      requestor: {
        userId: 'requestor-1',
        email: 'requestor@example.com',
        displayName: 'Requestor User',
      },
      requestorEmail: 'requestor@example.com',
      status: 'To Do',
      parentTaskId: null,
      assignees: [
        {
          userId: 'user-2',
          email: 'teammate@example.com',
          displayName: 'Teammate User',
        },
      ],
      tags: [
        {
          id: 22,
          name: 'Draft Tag',
          color: '#123456',
          createdUtc: Date.now(),
          createdBy: 'Draft User',
        },
      ],
      customFieldValues: [],
      customFieldsTouched: [],
      newTaskDestination: 'project:5',
      detailsExpanded: true,
      sidebarVisible: false,
    };

    fixture.componentRef.setInput('task', task);
    fixture.componentRef.setInput('initialDraft', draft);
    fixture.detectChanges();

    expect(component['taskForm'].getRawValue()).toMatchObject({
      title: draft.title,
      description: draft.description,
      dueDate: draft.dueDate,
      priority: draft.priority,
      projectId: draft.projectId,
      requestorEmail: draft.requestorEmail,
      status: draft.status,
      parentTaskId: draft.parentTaskId,
    });
    expect(component['selectedRequestor']()).toEqual(draft.requestor);
    expect(component['selectedAssignees']()).toEqual(draft.assignees);
    expect(component['selectedTags']()).toEqual(draft.tags);
    expect(component['sidebarVisible']()).toBe(false);
    expect(component['hasChanges']()).toBe(true);
  });

  it('should restore the stored draft after the form is destroyed', () => {
    const draftChangeSpy = vi.spyOn(component.draftChange, 'emit');

    fixture.componentRef.setInput('task', createParentTask());
    fixture.detectChanges();

    component['taskForm'].patchValue({ title: 'Updated draft title' });
    fixture.destroy();

    expect(draftChangeSpy).toHaveBeenCalled();
    expect(draftChangeSpy.mock.calls.at(-1)?.[0]).toMatchObject({
      requestor: null,
      requestorEmail: '',
      title: 'Updated draft title',
    });
    expect(taskEditorDraftStore.draft()?.title).toBe('Updated draft title');
  });

  it('should hydrate an edited task without re-entering the form reset cycle', () => {
    const patchValueSpy = vi.spyOn(component['taskForm'], 'patchValue');

    fixture.componentRef.setInput('task', createParentTask());
    fixture.detectChanges();

    expect(patchValueSpy).toHaveBeenCalledTimes(1);
  });

  it('should detect title changes immediately for existing tasks', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    expect(component['hasChanges']()).toBe(false);

    component['taskForm'].patchValue({ title: 'Existing task updated' });

    expect(component['hasChanges']()).toBe(true);
    expect(store.updateTask).not.toHaveBeenCalled();
  });

  it('should immediately persist status changes for existing tasks', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    component['onStatusSelected']({
      id: 2,
      name: 'Completed',
      color: '#22c55e',
      sortOrder: 1,
      isSystem: true,
    });

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        status: 'Completed',
        priority: 'Medium',
        assignees: [],
        tags: [],
      }),
    );
    expect(toastService.success).toHaveBeenCalledWith('Task status updated successfully');
  });

  it('should immediately persist assignee changes for existing tasks', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    component['onAssigneeAdded']({
      userId: 'user-2',
      email: 'teammate@example.com',
      displayName: 'Teammate User',
    });

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        assignees: [
          expect.objectContaining({
            user: expect.objectContaining({
              id: 'user-2',
              email: 'teammate@example.com',
              displayName: 'Teammate User',
            }),
          }),
        ],
      }),
    );
    expect(toastService.success).toHaveBeenCalledWith('Task assignees updated successfully');
  });

  it('should immediately persist assignee removal for existing tasks', () => {
    fixture.componentRef.setInput(
      'task',
      createExistingTask({
        assignees: [
          {
            id: 1,
            user: {
              id: 'user-2',
              email: 'teammate@example.com',
              displayName: 'Teammate User',
            },
            createdUtc: Date.now(),
          },
        ],
      }),
    );
    fixture.detectChanges();

    component['onAssigneeRemoved']('teammate@example.com');

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        assignees: [],
      }),
    );
  });

  it('should immediately persist requestor selection for existing tasks', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    component['onRequestorSelected']({
      id: 'requestor-1',
      email: 'requestor@example.com',
      displayName: 'Requestor User',
    });

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        requestor: expect.objectContaining({
          id: 'requestor-1',
          email: 'requestor@example.com',
          displayName: 'Requestor User',
        }),
        requestorEmail: 'requestor@example.com',
      }),
    );
    expect(toastService.success).toHaveBeenCalledWith('Task requestor updated successfully');
  });

  it('should immediately persist requestor removal for existing tasks', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    fixture.componentRef.setInput(
      'task',
      createExistingTask({
        requestor: {
          id: 'requestor-1',
          email: 'requestor@example.com',
          displayName: 'Requestor User',
        },
        requestorEmail: 'requestor@example.com',
      }),
    );
    fixture.detectChanges();

    component['clearRequestorSelection']();

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        requestor: null,
        requestorEmail: null,
      }),
    );
  });

  it('should immediately persist priority changes after initialization', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    expect(store.updateTask).not.toHaveBeenCalled();

    component['taskForm'].patchValue({ priority: 'High' });

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        priority: 'High',
      }),
    );
    expect(toastService.success).toHaveBeenCalledWith('Task priority updated successfully');
  });

  it('should immediately persist due date changes after initialization', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    expect(store.updateTask).not.toHaveBeenCalled();

    component['taskForm'].patchValue({ dueDate: '2026-04-10' });

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        dueDate: '2026-04-10T12:00:00.000Z',
      }),
    );
    expect(toastService.success).toHaveBeenCalledWith('Task due date updated successfully');
  });

  it('should immediately persist tag changes for existing tasks', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    component['onTagAdded']({
      id: 8,
      name: 'Urgent',
      color: '#ff0000',
      createdUtc: Date.now(),
      createdBy: 'Owner User',
    });

    expect(store.updateTask).toHaveBeenCalledWith(
      25,
      expect.objectContaining({
        tags: [expect.objectContaining({ id: 8, name: 'Urgent' })],
      }),
    );
    expect(toastService.success).toHaveBeenCalledWith('Task tags updated successfully');
  });

  it('should roll back immediate field changes when persistence fails', () => {
    store.updateTask.mockReturnValueOnce(
      throwError(() => ({
        error: {
          error: 'Could not save priority',
        },
      })),
    );
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    component['taskForm'].patchValue({ priority: 'High' });

    expect(component['taskForm'].get('priority')?.value).toBe('Medium');
    expect(toastService.error).toHaveBeenCalledWith('Update Failed', 'Could not save priority');
  });

  it('should ignore immediate field changes when computing existing-task dirty state', () => {
    fixture.componentRef.setInput('task', createExistingTask());
    fixture.detectChanges();

    component['taskForm'].patchValue({ priority: 'High' });

    expect(component['hasChanges']()).toBe(false);
  });

  it('should not immediately persist changes while creating a task', () => {
    fixture.detectChanges();

    component['taskForm'].patchValue({
      priority: 'High',
      dueDate: '2026-04-10',
    });
    component['onRequestorSelected']({
      id: 'requestor-1',
      email: 'requestor@example.com',
      displayName: 'Requestor User',
    });
    component['onTagAdded']({
      id: 8,
      name: 'Urgent',
      color: '#ff0000',
      createdUtc: Date.now(),
      createdBy: 'Owner User',
    });

    expect(store.updateTask).not.toHaveBeenCalled();
  });

  it('should hydrate an Entra requestor and requestor email from the task', () => {
    fixture.componentRef.setInput('task', {
      id: 25,
      title: 'Existing task',
      status: 'To Do',
      priority: 'Medium',
      projectId: 5,
      dueDate: null,
      requestor: {
        id: 'requestor-1',
        email: 'requestor@example.com',
        displayName: 'Requestor User',
        photoUrl: '/task-tracker/users/requestor-1/photo',
      },
      requestorEmail: 'requestor@example.com',
      assignees: [],
      tags: [],
      owner: {
        id: 'owner-1',
        email: 'owner@example.com',
        displayName: 'Owner User',
      },
      createdUtc: Date.now(),
      createdBy: 'Owner User',
      customFieldValues: [],
      subTasks: [],
    } as Task);

    fixture.detectChanges();

    expect(component['selectedRequestor']()).toEqual(
      expect.objectContaining({
        userId: 'requestor-1',
        email: 'requestor@example.com',
        displayName: 'Requestor User',
      }),
    );
    expect(component['selectedRequestor']()?.photoUrl).toContain(
      '/task-tracker/users/requestor-1/photo',
    );
    expect(component['taskForm'].get('requestorEmail')?.value).toBe('requestor@example.com');
    expect(component['selectedRequestorUser']()).toEqual(
      expect.objectContaining({
        id: 'requestor-1',
        email: 'requestor@example.com',
        displayName: 'Requestor User',
      }),
    );
  });

  it('should keep an external requestor email without selecting an Entra requestor', () => {
    fixture.componentRef.setInput('task', {
      id: 25,
      title: 'Existing task',
      status: 'To Do',
      priority: 'Medium',
      projectId: 5,
      dueDate: null,
      requestor: null,
      requestorEmail: 'external@example.com',
      assignees: [],
      tags: [],
      owner: {
        id: 'owner-1',
        email: 'owner@example.com',
        displayName: 'Owner User',
      },
      createdUtc: Date.now(),
      createdBy: 'Owner User',
      customFieldValues: [],
      subTasks: [],
    } as Task);

    fixture.detectChanges();

    expect(component['selectedRequestor']()).toBeNull();
    expect(component['taskForm'].get('requestorEmail')?.value).toBe('external@example.com');
    expect(component['externalRequestorEmail']()).toBe('external@example.com');
  });

  it('should submit the selected requestor and requestor email', () => {
    const submittedSpy = vi.spyOn(component.submitted, 'emit');
    fixture.detectChanges();

    component['taskForm'].patchValue({
      title: 'Task with requestor',
      requestorEmail: 'requestor@example.com',
    });
    component['onRequestorSelected']({
      id: 'requestor-1',
      email: 'requestor@example.com',
      displayName: 'Requestor User',
    });

    component['onSubmit']();

    expect(submittedSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        requestor: {
          id: 'requestor-1',
          email: 'requestor@example.com',
          displayName: 'Requestor User',
          photoUrl: undefined,
        },
        requestorEmail: 'requestor@example.com',
      }),
    );
  });

  it('should block submit when a required Date custom field is missing', () => {
    const submittedSpy = vi.spyOn(component.submitted, 'emit');
    store.personalCustomFields.set([
      {
        id: 5,
        projectId: null,
        label: 'Target Date',
        fieldType: 'Date',
        isRequired: true,
        displayOrder: 0,
        options: [],
        createdUtc: Date.now(),
        createdBy: 'Owner User',
      },
    ]);
    fixture.detectChanges();

    component['taskForm'].patchValue({ title: 'Task with required date' });
    component['onSubmit']();

    expect(submittedSpy).not.toHaveBeenCalled();
    expect(component['customFieldsTouched']().has(5)).toBe(true);
  });

  it('should submit Date custom field values', () => {
    const submittedSpy = vi.spyOn(component.submitted, 'emit');
    store.personalCustomFields.set([
      {
        id: 5,
        projectId: null,
        label: 'Target Date',
        fieldType: 'Date',
        isRequired: true,
        displayOrder: 0,
        options: [],
        createdUtc: Date.now(),
        createdBy: 'Owner User',
      },
    ]);
    fixture.detectChanges();

    component['taskForm'].patchValue({ title: 'Task with date' });
    component['onCustomFieldValueChange'](5, {
      customFieldDefinitionId: 5,
      dateValue: '2026-05-03',
    });
    component['onSubmit']();

    expect(submittedSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        customFieldValues: [
          expect.objectContaining({
            customFieldDefinitionId: 5,
            dateValue: '2026-05-03',
          }),
        ],
      }),
    );
  });

  it('should block submit when a required Employee custom field is missing', () => {
    const submittedSpy = vi.spyOn(component.submitted, 'emit');
    store.personalCustomFields.set([
      {
        id: 6,
        projectId: null,
        label: 'Account Manager',
        fieldType: 'Employee',
        isRequired: true,
        displayOrder: 0,
        options: [],
        createdUtc: Date.now(),
        createdBy: 'Owner User',
      },
    ]);
    fixture.detectChanges();

    component['taskForm'].patchValue({ title: 'Task with required employee' });
    component['onSubmit']();

    expect(submittedSpy).not.toHaveBeenCalled();
    expect(component['customFieldsTouched']().has(6)).toBe(true);
  });

  it('should submit Employee custom field values', () => {
    const submittedSpy = vi.spyOn(component.submitted, 'emit');
    store.personalCustomFields.set([
      {
        id: 6,
        projectId: null,
        label: 'Account Manager',
        fieldType: 'Employee',
        isRequired: true,
        displayOrder: 0,
        options: [],
        createdUtc: Date.now(),
        createdBy: 'Owner User',
      },
    ]);
    fixture.detectChanges();

    component['taskForm'].patchValue({ title: 'Task with employee' });
    component['onCustomFieldValueChange'](6, {
      customFieldDefinitionId: 6,
      employeeValue: {
        id: 'employee-1',
        email: 'employee@atwell.com',
        displayName: 'Employee User',
      },
    });
    component['onSubmit']();

    expect(submittedSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        customFieldValues: [
          expect.objectContaining({
            customFieldDefinitionId: 6,
            employeeValue: {
              id: 'employee-1',
              email: 'employee@atwell.com',
              displayName: 'Employee User',
            },
          }),
        ],
      }),
    );
  });

  it('should clear the selected requestor when the email no longer matches', () => {
    fixture.detectChanges();

    component['onRequestorSelected']({
      id: 'requestor-1',
      email: 'requestor@example.com',
      displayName: 'Requestor User',
    });
    component['taskForm'].patchValue({ requestorEmail: 'external@example.com' });
    fixture.detectChanges();

    expect(component['selectedRequestor']()).toBeNull();
    expect(component['taskForm'].get('requestorEmail')?.value).toBe('external@example.com');
  });

  it('should clear both the selected requestor and requestor email', () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    fixture.detectChanges();

    component['onRequestorSelected']({
      id: 'requestor-1',
      email: 'requestor@example.com',
      displayName: 'Requestor User',
    });

    component['clearRequestorSelection']();

    expect(component['selectedRequestor']()).toBeNull();
    expect(component['taskForm'].get('requestorEmail')?.value).toBe('');
    expect(component['externalRequestorEmail']()).toBeNull();
    expect(confirmSpy).toHaveBeenCalledWith('Are you sure you want to remove the requestor?');
  });

  it('should keep the requestor when removal is not confirmed', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false);
    fixture.detectChanges();

    component['onRequestorSelected']({
      id: 'requestor-1',
      email: 'requestor@example.com',
      displayName: 'Requestor User',
    });

    component['clearRequestorSelection']();

    expect(component['selectedRequestor']()).toEqual(
      expect.objectContaining({
        userId: 'requestor-1',
        email: 'requestor@example.com',
        displayName: 'Requestor User',
      }),
    );
    expect(component['taskForm'].get('requestorEmail')?.value).toBe('requestor@example.com');
  });

  it('should track Employee custom field changes in the task snapshot', () => {
    fixture.componentRef.setInput('task', {
      id: 25,
      title: 'Existing task',
      status: 'To Do',
      priority: 'Medium',
      projectId: undefined,
      dueDate: null,
      assignees: [],
      tags: [],
      owner: {
        id: 'owner-1',
        email: 'owner@example.com',
        displayName: 'Owner User',
      },
      createdUtc: Date.now(),
      createdBy: 'Owner User',
      customFieldValues: [
        {
          customFieldDefinitionId: 6,
          employeeValue: {
            id: 'employee-1',
            email: 'employee@atwell.com',
            displayName: 'Employee User',
          },
        },
      ],
      subTasks: [],
    } as Task);
    fixture.detectChanges();

    expect(component['hasChanges']()).toBe(false);

    component['onCustomFieldValueChange'](6, {
      customFieldDefinitionId: 6,
      employeeValue: {
        id: 'employee-2',
        email: 'employee2@atwell.com',
        displayName: 'Another Employee',
      },
    });

    expect(component['hasChanges']()).toBe(true);
  });

  it('should detect title changes immediately for existing tasks', () => {
    fixture.componentRef.setInput('task', {
      id: 25,
      title: 'Existing task',
      status: 'To Do',
      priority: 'Medium',
      projectId: 5,
      dueDate: null,
      assignees: [],
      tags: [],
      owner: {
        id: 'owner-1',
        email: 'owner@example.com',
        displayName: 'Owner User',
      },
      createdUtc: Date.now(),
      createdBy: 'Owner User',
      customFieldValues: [],
      subTasks: [],
    } as Task);
    fixture.detectChanges();

    expect(component['hasChanges']()).toBe(false);

    component['taskForm'].patchValue({ title: 'Existing task updated' });

    expect(component['hasChanges']()).toBe(true);
  });
});
