import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { TaskService } from '../../services/task-service';
import { StatusDefinition, Task } from '../../viewmodels/task';
import { TaskForm } from './task-form';

describe('TaskForm', () => {
  let component: TaskForm;
  let fixture: ComponentFixture<TaskForm>;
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
    completeTask: ReturnType<typeof vi.fn>;
  };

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
      completeTask: vi.fn(() => of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [TaskForm],
      providers: [
        provideZonelessChangeDetection(),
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

  it('should not complete sub-tasks when selecting Completed before save', () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const task: Task = {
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
    } as Task;

    fixture.componentRef.setInput('task', task);
    fixture.componentRef.setInput('projectId', 5);
    fixture.detectChanges();

    component['onStatusSelected']({
      id: 2,
      name: 'Completed',
      color: '#22c55e',
      sortOrder: 1,
      isSystem: true,
    });

    expect(confirmSpy).toHaveBeenCalledOnce();
    expect(store.completeTask).not.toHaveBeenCalled();
    expect(component['taskForm'].get('status')?.value).toBe('Completed');
  });

  it('should default a new sub-task to the parent project and lock destination changes', () => {
    const submittedSpy = vi.spyOn(component.submitted, 'emit');

    fixture.componentRef.setInput('projectId', 5);
    fixture.componentRef.setInput('parentTaskId', 11);
    fixture.componentRef.setInput('destinationSelectionRequired', true);
    fixture.detectChanges();

    expect(component['taskForm'].getRawValue().projectId).toBe(5);
    expect(component['newTaskDestination']()).toBe('project:5');
    expect(component['canChangeProject']()).toBe(false);

    component['onNewTaskDestinationChanged']({
      target: { value: 'personal' },
    } as unknown as Event);

    expect(component['taskForm'].getRawValue().projectId).toBe(5);

    component['taskForm'].patchValue({ title: 'Child Task' });
    component['onSubmit']();

    expect(submittedSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        title: 'Child Task',
        projectId: 5,
        parentTaskId: 11,
      }),
    );
  });

  it('should keep the project context for assignees when project selection is disabled', () => {
    store.projects.set([
      {
        id: 5,
        name: 'Project 5',
        createdUtc: Date.now(),
        createdBy: 'Owner User',
        currentUserRole: 'User',
        taskCount: 1,
        completedTaskCount: 0,
        subTasksEnabled: true,
        subTaskAssigneesEnabled: true,
        members: [
          {
            id: 1,
            user: {
              id: 'member-1',
              email: 'member@example.com',
              displayName: 'Member User',
            },
            role: 'User',
            createdUtc: Date.now(),
          },
        ],
        tags: [],
      },
    ]);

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

    expect(component['taskForm'].get('projectId')?.disabled).toBe(true);
    expect(component['projectIdSignal']()).toBe(5);
    expect(component['showAssigneeField']()).toBe(true);
    expect(component['projectUserOptions']()).toEqual([
      {
        id: 'member-1',
        email: 'member@example.com',
        displayName: 'Member User',
      },
    ]);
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
