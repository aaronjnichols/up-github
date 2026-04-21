import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { FileUpload } from 'app/components/file-upload/file-upload';
import { environment } from 'environments/environment';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TaskService } from '../../services/task-service';
import { TaskAttachment } from '../../viewmodels/task';
import { TaskAttachmentsModal } from './task-attachments-modal';

describe('TaskAttachmentsModal', () => {
  let fixture: ComponentFixture<TaskAttachmentsModal>;
  let component: TaskAttachmentsModal;
  let taskService: {
    getTaskAttachments: ReturnType<typeof vi.fn>;
    uploadTaskAttachment: ReturnType<typeof vi.fn>;
    deleteTaskAttachment: ReturnType<typeof vi.fn>;
  };

  const attachments: TaskAttachment[] = [
    {
      id: 1,
      uniqueId: 'guid-1',
      fileName: 'scope.pdf',
      contentType: 'application/pdf',
      azureUri: 'https://storage.example.com/scope.pdf',
    },
  ];

  beforeEach(async () => {
    taskService = {
      getTaskAttachments: vi.fn(() => of(attachments)),
      uploadTaskAttachment: vi.fn(() => of(attachments)),
      deleteTaskAttachment: vi.fn(() => of([])),
    };

    await TestBed.configureTestingModule({
      imports: [TaskAttachmentsModal],
      providers: [
        provideZonelessChangeDetection(),
        { provide: TaskService, useValue: taskService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskAttachmentsModal);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('taskId', 5);
    fixture.componentRef.setInput('visible', true);
  });

  it('TaskAttachmentsModal_RendersEmptyState_WhenNoAttachmentsExist', () => {
    taskService.getTaskAttachments.mockReturnValue(of([]));

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No attachments yet');
  });

  it('TaskAttachmentsModal_RendersExistingAttachments_WhenLoaded', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('scope.pdf');
    expect(taskService.getTaskAttachments).toHaveBeenCalledWith(5);
  });

  it('TaskAttachmentsModal_RendersSharedUploader_WhenEditable', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('app-file-upload')).not.toBeNull();
  });

  it('TaskAttachmentsModal_BuildsUploadEndpoint_FromEnvironmentApiUrl', () => {
    fixture.detectChanges();

    expect(component['uploadEndpoint']()).toEqual({
      url: `${environment.apiUrl}/task-tracker/tasks/5/attachments`,
      method: 'POST',
      fileFieldName: 'file',
    });
  });

  it('TaskAttachmentsModal_RefreshesAttachments_WhenUploadCompletes', () => {
    const emitSpy = vi.spyOn(component.attachmentsChanged, 'emit');
    fixture.detectChanges();
    const fileUpload = fixture.debugElement.query(By.directive(FileUpload)).componentInstance as
      | FileUpload
      | undefined;
    const resetQueueSpy = vi.spyOn(fileUpload!, 'resetQueue');

    taskService.getTaskAttachments.mockReturnValue(
      of([
        ...attachments,
        {
          id: 2,
          uniqueId: 'guid-2',
          fileName: 'photo.png',
          contentType: 'image/png',
          azureUri: 'https://storage.example.com/photo.png',
        },
      ]),
    );
    component['onUploadCompleted']({
      files: [
        {
          id: 'queued-1',
          file: new File(['x'], 'photo.png', { type: 'image/png' }),
          name: 'photo.png',
          size: 1,
          type: 'image/png',
          relativePath: null,
          progress: 100,
          status: 'success',
          errorMessage: null,
          response: null,
        },
      ],
    });

    expect(taskService.getTaskAttachments).toHaveBeenCalledTimes(2);
    expect(resetQueueSpy).toHaveBeenCalledOnce();
    expect(emitSpy).toHaveBeenLastCalledWith(
      expect.arrayContaining([
        expect.objectContaining({ fileName: 'scope.pdf' }),
        expect.objectContaining({ fileName: 'photo.png' }),
      ]),
    );
  });

  it('TaskAttachmentsModal_RemovesAttachment_AndEmitsUpdatedAttachments', () => {
    const emitSpy = vi.spyOn(component.attachmentsChanged, 'emit');
    fixture.detectChanges();

    component['removeAttachment'](attachments[0]);

    expect(taskService.deleteTaskAttachment).toHaveBeenCalledWith(5, 1);
    expect(emitSpy).toHaveBeenCalledWith([]);
  });

  it('TaskAttachmentsModal_HidesMutatingControls_WhenReadOnly', () => {
    fixture.componentRef.setInput('readOnly', true);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Upload files');
    expect(fixture.nativeElement.querySelector('app-file-upload')).toBeNull();
    expect(fixture.nativeElement.querySelector('button.text-error')).toBeNull();
  });

  it('TaskAttachmentsModal_DoesNotRefreshAttachments_WhenUploadCompletionHasNoFiles', () => {
    fixture.detectChanges();

    component['onUploadCompleted']({ files: [] });

    expect(taskService.getTaskAttachments).toHaveBeenCalledTimes(1);
  });
});
