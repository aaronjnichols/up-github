import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FileUpload } from 'app/components/file-upload/file-upload';
import {
  FileUploadCompletedEvent,
  FileUploadEndpointConfig,
} from 'app/components/file-upload/file-upload.models';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { environment } from 'environments/environment';
import { TaskService } from '../../services/task-service';
import { TaskAttachment } from '../../viewmodels/task';

@Component({
  selector: 'app-task-attachments-modal',
  imports: [FileUpload, Icon, Modal],
  template: `
    <app-modal [(visible)]="visible" title="Manage Attachments" width="Large" height="Medium">
      <div class="flex h-full min-h-0 flex-col gap-4">
        @if (!readOnly()) {
          <div class="rounded-xl border border-base-200/70 bg-base-200/20 p-4">
            <div class="mb-3 flex items-center gap-2 text-sm font-semibold text-base-content/70">
              <app-icon iconCode="upload_file" class="text-[18px]" />
              Upload files
            </div>
            <app-file-upload
              [endpoint]="uploadEndpoint()"
              startMode="manual"
              [multiple]="true"
              [compact]="true"
              browseLabel="Choose files"
              dropLabel="Drag and drop files here"
              hintText="Drop files here or browse to add them to the upload queue"
              (uploadCompleted)="onUploadCompleted($event)" />
          </div>
        }

        <div class="flex items-center justify-between gap-3">
          <div>
            <div class="text-sm font-semibold text-base-content/80">Current attachments</div>
            <div class="text-xs text-base-content/45">
              {{ attachmentCountLabel() }}
            </div>
          </div>
        </div>

        <div class="min-h-0 flex-1 overflow-y-auto">
          @if (attachmentsState().length === 0) {
            <div
              class="flex h-full min-h-40 items-center justify-center rounded-xl border border-dashed border-base-200 bg-base-100/40 px-4 text-sm text-base-content/45 italic">
              No attachments yet
            </div>
          } @else {
            <div class="space-y-3">
              @for (attachment of attachmentsState(); track attachment.id) {
                <div
                  class="flex items-center justify-between gap-3 rounded-xl border border-base-200/70 bg-base-100 px-4 py-3">
                  <div class="min-w-0">
                    <div class="truncate text-sm font-semibold text-base-content">
                      {{ attachment.fileName }}
                    </div>
                    <div class="truncate text-xs text-base-content/45">
                      {{ attachment.contentType }}
                    </div>
                  </div>
                  <div class="flex shrink-0 items-center gap-2">
                    <a
                      class="btn btn-ghost btn-xs"
                      [href]="attachment.azureUri || null"
                      target="_blank"
                      rel="noreferrer">
                      <app-icon iconCode="open_in_new" [size]="16" />
                    </a>
                    <a
                      class="btn btn-ghost btn-xs"
                      [href]="attachment.azureUri || null"
                      [attr.download]="attachment.fileName">
                      <app-icon iconCode="download" [size]="16" />
                    </a>
                    @if (!readOnly()) {
                      <button
                        type="button"
                        class="btn text-error btn-ghost btn-xs"
                        [disabled]="removingAttachmentIds().has(attachment.id)"
                        (click)="removeAttachment(attachment)">
                        @if (removingAttachmentIds().has(attachment.id)) {
                          <span class="loading loading-xs loading-spinner"></span>
                        } @else {
                          <app-icon iconCode="delete" [size]="16" />
                        }
                      </button>
                    }
                  </div>
                </div>
              }
            </div>
          }
        </div>
      </div>
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskAttachmentsModal {
  private readonly taskService = inject(TaskService);
  private readonly destroyRef = inject(DestroyRef);

  readonly taskId = input<number | null>(null);
  readonly attachments = input<TaskAttachment[]>([]);
  readonly readOnly = input(false);
  readonly visible = model(false);

  readonly attachmentsChanged = output<TaskAttachment[]>();

  protected readonly fileUpload = viewChild(FileUpload);
  protected readonly attachmentsState = signal<TaskAttachment[]>([]);
  protected readonly removingAttachmentIds = signal<Set<number>>(new Set());
  protected readonly attachmentCountLabel = computed(() => {
    const count = this.attachmentsState().length;
    return count === 1 ? '1 attachment' : `${count} attachments`;
  });
  protected readonly uploadEndpoint = computed<FileUploadEndpointConfig>(() => ({
    url: `${environment.apiUrl}/task-tracker/tasks/${this.taskId() ?? 0}/attachments`,
    method: 'POST',
    fileFieldName: 'file',
  }));

  constructor() {
    effect(() => {
      this.attachmentsState.set(this.attachments());
    });

    effect(() => {
      if (!this.visible() || !this.taskId()) {
        return;
      }
      this.refreshAttachments();
    });
  }

  protected onUploadCompleted(event: FileUploadCompletedEvent) {
    if (event.files.length === 0) {
      return;
    }
    this.fileUpload()?.resetQueue();
    this.refreshAttachments();
  }

  protected removeAttachment(attachment: TaskAttachment) {
    if (this.readOnly()) {
      return;
    }
    const taskId = this.taskId();
    if (!taskId) {
      return;
    }

    this.removingAttachmentIds.update((ids) => new Set([...ids, attachment.id]));
    this.taskService
      .deleteTaskAttachment(taskId, attachment.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (attachments) => {
          this.updateAttachments(attachments);
          this.removingAttachmentIds.update((ids) => {
            const next = new Set(ids);
            next.delete(attachment.id);
            return next;
          });
        },
        error: () => {
          this.removingAttachmentIds.update((ids) => {
            const next = new Set(ids);
            next.delete(attachment.id);
            return next;
          });
        },
      });
  }

  private refreshAttachments() {
    const taskId = this.taskId();
    if (!taskId) {
      return;
    }
    this.taskService
      .getTaskAttachments(taskId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (attachments) => this.updateAttachments(attachments),
        error: () => undefined,
      });
  }

  private updateAttachments(attachments: TaskAttachment[]) {
    this.attachmentsState.set(attachments);
    this.attachmentsChanged.emit(attachments);
  }
}
