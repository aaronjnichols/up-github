import { provideZonelessChangeDetection, signal, WritableSignal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ToastService } from 'app/components/toast/toast.service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { TaskService } from '../../services/task-service';
import { StatusDefinition, Task } from '../../viewmodels/task';
import { TaskEditorDraftStore } from './task-editor-draft-store';
import { TaskForm } from './task-form';

describe('TaskForm attachments', () => {
  let fixture: ComponentFixture<TaskForm>;
  let store: {
    projects: ReturnType<typeof signal>;
    tasks: WritableSignal<Task[]>;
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
    patchLocalTask: ReturnType<typeof vi.fn>;
  };
  let toastService: {
    success: ReturnType<typeof vi.fn>;
    error: ReturnType<typeof vi.fn>;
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
      patchLocalTask: vi.fn((id: number, task: Partial<Task>) => {
        store.tasks.update((tasks) =>
          tasks.map((existingTask) =>
            existingTask.id === id ? ({ ...existingTask, ...task } as Task) : existingTask,
          ),
        );
      }),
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
          template: `
            @if (task()) {
              <button class="attachments-launcher" (click)="showAttachmentsManager.set(true)">
                {{ attachments().length > 0 ? attachments().length : 'No' }}
              </button>
              @if (showAttachmentsManager()) {
                <div class="attachments-modal-open">modal open</div>
              }
            }
          `,
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(TaskForm);
  });

  it('TaskForm_DisplaysAttachmentCount_WhenTaskHasFiles', () => {
    fixture.componentRef.setInput(
      'task',
      createTask([
        {
          id: 1,
          uniqueId: 'guid-1',
          fileName: 'estimate.pdf',
          contentType: 'application/pdf',
          azureUri: 'https://storage.example.com/estimate.pdf',
        },
        {
          id: 2,
          uniqueId: 'guid-2',
          fileName: 'site-photo.png',
          contentType: 'image/png',
          azureUri: 'https://storage.example.com/site-photo.png',
        },
      ]),
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.attachments-launcher')?.textContent).toContain(
      '2',
    );
  });

  it('TaskForm_ShowsEmptyCount_WhenNoAttachments', () => {
    fixture.componentRef.setInput('task', createTask([]));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.attachments-launcher')?.textContent).toContain(
      'No',
    );
  });

  it('TaskForm_OpensAttachmentManagerModal_WhenLauncherClicked', () => {
    fixture.componentRef.setInput(
      'task',
      createTask([
        {
          id: 1,
          uniqueId: 'guid-1',
          fileName: 'estimate.pdf',
          contentType: 'application/pdf',
          azureUri: 'https://storage.example.com/estimate.pdf',
        },
      ]),
    );
    fixture.detectChanges();

    const launcher = fixture.nativeElement.querySelector(
      '.attachments-launcher',
    ) as HTMLButtonElement;
    launcher.click();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.attachments-modal-open')).not.toBeNull();
  });

  it('TaskForm_PatchesTaskState_WhenAttachmentsChange', () => {
    const submittedSpy = vi.spyOn(fixture.componentInstance.submitted, 'emit');
    const task = createTask([
      {
        id: 1,
        uniqueId: 'guid-1',
        fileName: 'estimate.pdf',
        contentType: 'application/pdf',
        azureUri: 'https://storage.example.com/estimate.pdf',
      },
    ]);
    store.tasks.set([task]);
    fixture.componentRef.setInput('task', task);
    fixture.detectChanges();

    const nextAttachments = [
      ...task.attachments!,
      {
        id: 2,
        uniqueId: 'guid-2',
        fileName: 'site-photo.png',
        contentType: 'image/png',
        azureUri: 'https://storage.example.com/site-photo.png',
      },
    ];

    fixture.componentInstance['onAttachmentsChanged'](nextAttachments);

    expect(store.patchLocalTask).toHaveBeenCalledWith(task.id, { attachments: nextAttachments });
    expect(submittedSpy).not.toHaveBeenCalled();
  });

  it('TaskForm_UsesPatchedAttachments_WhenEditorReopens', () => {
    const task = createTask([
      {
        id: 1,
        uniqueId: 'guid-1',
        fileName: 'estimate.pdf',
        contentType: 'application/pdf',
        azureUri: 'https://storage.example.com/estimate.pdf',
      },
    ]);
    store.tasks.set([task]);
    fixture.componentRef.setInput('task', store.tasks()[0]);
    fixture.detectChanges();

    const nextAttachments = [
      ...task.attachments!,
      {
        id: 2,
        uniqueId: 'guid-2',
        fileName: 'site-photo.png',
        contentType: 'image/png',
        azureUri: 'https://storage.example.com/site-photo.png',
      },
    ];

    fixture.componentInstance['onAttachmentsChanged'](nextAttachments);
    fixture.destroy();

    const reopenedFixture = TestBed.createComponent(TaskForm);
    reopenedFixture.componentRef.setInput('task', store.tasks()[0]);
    reopenedFixture.detectChanges();

    expect(
      reopenedFixture.nativeElement.querySelector('.attachments-launcher')?.textContent,
    ).toContain('2');
  });
});

function createTask(attachments: NonNullable<Task['attachments']>): Task {
  return {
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
    attachments,
  } as Task;
}
