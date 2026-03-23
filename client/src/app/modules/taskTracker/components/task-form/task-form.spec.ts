import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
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
    addCustomFieldOption: ReturnType<typeof vi.fn>;
    addProjectMember: ReturnType<typeof vi.fn>;
  };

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
      addCustomFieldOption: vi.fn(() => of(void 0)),
      addProjectMember: vi.fn(() => of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [TaskForm],
      providers: [
        provideZonelessChangeDetection(),
        TaskEditorDraftStore,
        { provide: TaskTrackerStore, useValue: store },
        { provide: TaskService, useValue: {} },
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
      status: draft.status,
      parentTaskId: draft.parentTaskId,
    });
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
