import { HttpClient, HttpEvent, HttpEventType, HttpRequest } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Button } from 'app/components/button/button';
import {
  FileUploadCompletedEvent,
  FileUploadEndpointConfig,
  FileUploadFailedEvent,
  QueuedUploadFile,
  UploadBatchMode,
  UploadStartMode,
} from 'app/components/file-upload/file-upload.models';
import {
  buildUploadFormData,
  createQueuedUploadFile,
  formatFileSize,
  resolveFilesFromDropWithDirectories,
  resolveFilesFromInput,
  validateResolvedFile,
} from 'app/components/file-upload/file-upload.utils';
import { Icon, IconCode } from 'app/components/icon/icon';

@Component({
  selector: 'app-file-upload',
  imports: [Button, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col" [class]="containerClasses()">
      <input
        #fileInput
        type="file"
        class="hidden"
        [attr.accept]="accept()"
        [attr.multiple]="multiple() ? '' : null"
        [attr.webkitdirectory]="allowDirectories() ? '' : null"
        [disabled]="disabled()"
        (change)="onFileInputChange($event)" />

      <div
        class="relative overflow-hidden border border-base-300 bg-linear-to-br from-base-100 via-base-100 to-base-200/70 shadow-sm transition-all duration-200"
        [class]="dropZoneClasses()"
        [attr.aria-disabled]="disabled()"
        [attr.tabindex]="disabled() ? -1 : 0"
        role="button"
        (click)="openFilePicker()"
        (keydown.enter)="openFilePicker()"
        (keydown.space)="openFilePicker(); $event.preventDefault()"
        (dragenter)="onDragEnter($event)"
        (dragleave)="onDragLeave($event)"
        (dragover)="onDragOver($event)"
        (drop)="onDrop($event)">
        <div
          class="pointer-events-none absolute inset-0 bg-radial from-primary/8 via-transparent to-transparent opacity-0 transition-opacity duration-200"
          [class.opacity-100]="isDragging()"></div>

        <div
          class="relative flex flex-col items-center text-center"
          [class.gap-3]="compact()"
          [class.gap-4]="!compact()">
          <div
            class="flex items-center justify-center border border-base-300 bg-base-100 text-base-content shadow-sm"
            [class]="dropZoneIconClasses()"
            [class.border-primary]="isDragging()"
            [class.text-primary]="isDragging()">
            <app-icon [iconCode]="allowDirectories() ? 'folder_open' : 'upload_file'" />
          </div>

          <div [class]="compact() ? 'space-y-0.5' : 'space-y-1'">
            <p class="font-semibold text-base-content" [class.text-sm]="compact()">
              {{ dropLabel() }}
            </p>
            @if (hintText()) {
              <p
                class="text-base-content/70"
                [class.text-xs]="compact()"
                [class.text-sm]="!compact()">
                {{ hintText() }}
              </p>
            }
          </div>

          <div
            class="flex flex-wrap items-center justify-center"
            [class.gap-2]="compact()"
            [class.gap-3]="!compact()">
            <app-button
              text="{{ browseLabel() }}"
              color="Primary"
              [size]="compact() ? 'Small' : 'Medium'"
              [disabled]="disabled()"
              (click)="openFilePicker(); $event.stopPropagation()" />
            @if (startMode() === 'manual' && canUpload()) {
              <app-button
                text="Upload"
                color="Neutral"
                [size]="compact() ? 'Small' : 'Medium'"
                [disabled]="disabled() || !hasQueuedFiles() || isUploading()"
                [loading]="isUploading()"
                (click)="startUpload(); $event.stopPropagation()" />
            }
            <app-button
              text="Clear"
              color="Ghost"
              [size]="compact() ? 'Small' : 'Medium'"
              [disabled]="disabled() || !queue().length || isUploading()"
              (click)="clearFiles(); $event.stopPropagation()" />
          </div>
        </div>
      </div>

      @if (queue().length) {
        <div class="border border-base-300 bg-base-100 shadow-sm" [class]="queuePanelClasses()">
          <div
            class="flex flex-wrap items-center justify-between gap-3"
            [class.mb-3]="compact()"
            [class.mb-4]="!compact()">
            <div>
              <p class="font-semibold text-base-content">Upload queue</p>
              <p
                class="text-base-content/70"
                [class.text-xs]="compact()"
                [class.text-sm]="!compact()">
                {{ validFileCount() }} valid, {{ rejectedFileCount() }} rejected
              </p>
            </div>
            <div
              class="text-base-content/70"
              [class.text-xs]="compact()"
              [class.text-sm]="!compact()">
              {{ totalSizeLabel() }}
            </div>
          </div>

          <div class="flex flex-col" [class.gap-2]="compact()" [class.gap-3]="!compact()">
            @for (file of queue(); track file.id) {
              <div class="border border-base-300 bg-base-100" [class]="queueItemClasses()">
                <div class="flex flex-wrap items-start justify-between gap-3">
                  <div class="min-w-0 flex-1">
                    <div class="flex items-center gap-2">
                      <app-icon
                        [iconCode]="getStatusIcon(file.status)"
                        [class]="getStatusClass(file.status)" />
                      <span class="truncate font-medium" [class.text-sm]="compact()">{{
                        file.name
                      }}</span>
                    </div>
                    @if (file.relativePath && file.relativePath !== file.name) {
                      <p
                        class="mt-1 truncate text-base-content/60"
                        [class.text-xs]="compact()"
                        [class.text-sm]="!compact()">
                        {{ file.relativePath }}
                      </p>
                    }
                    <div
                      class="mt-2 flex flex-wrap gap-x-3 gap-y-1 text-xs text-base-content/50 uppercase">
                      <span>{{ formatFileSize(file.size) }}</span>
                      <span>{{ getStatusLabel(file.status) }}</span>
                    </div>
                    @if (file.status === 'uploading' || file.status === 'success') {
                      <progress
                        class="progress mt-3 w-full progress-primary"
                        [value]="file.progress"
                        max="100"></progress>
                    }
                    @if (file.errorMessage) {
                      <p
                        class="mt-2 text-error"
                        [class.text-xs]="compact()"
                        [class.text-sm]="!compact()">
                        {{ file.errorMessage }}
                      </p>
                    }
                  </div>

                  <button
                    type="button"
                    class="btn btn-square btn-ghost btn-sm"
                    [disabled]="disabled() || file.status === 'uploading'"
                    [attr.aria-label]="'Remove ' + file.name"
                    (click)="removeFile(file.id)">
                    <app-icon iconCode="close" />
                  </button>
                </div>
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
})
export class FileUpload {
  private readonly httpClient = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);

  /** Upload target and multipart request configuration. */
  readonly endpoint = input.required<FileUploadEndpointConfig>();
  /** Whether files start uploading immediately or wait for manual action. */
  readonly startMode = input<UploadStartMode>('manual');
  /** Whether multiple files can be selected in one interaction. */
  readonly multiple = input(true);
  /** Accepted file types using the native input `accept` format. */
  readonly accept = input<string | null>(null);
  /** Maximum number of valid files retained in the queue. */
  readonly maxFiles = input<number | null>(null);
  /** Maximum file size allowed for each file. */
  readonly maxFileSizeBytes = input<number | null>(null);
  /** Whether the component is interactive. */
  readonly disabled = input(false);
  /** Whether folders can be selected or dropped. */
  readonly allowDirectories = input(false);
  /** Browse action label shown inside the drop zone. */
  readonly browseLabel = input('Browse files');
  /** Primary drag-and-drop instruction shown inside the drop zone. */
  readonly dropLabel = input('Drag and drop files here');
  /** Supporting helper text shown below the title. */
  readonly hintText = input<string | null>('Drop files or click browse to add them to the queue');
  /** Whether to render the component-managed upload action. */
  readonly showUploadAction = input(true);
  /** Whether to use the compact density layout. */
  readonly compact = input(false);

  /** Emitted whenever the visible queue changes. */
  readonly queueChanged = output<QueuedUploadFile[]>();
  /** Emitted after one or more files upload successfully. */
  readonly uploadCompleted = output<FileUploadCompletedEvent>();
  /** Emitted after one or more files fail to upload. */
  readonly uploadFailed = output<FileUploadFailedEvent>();

  protected readonly fileInput = viewChild.required<ElementRef<HTMLInputElement>>('fileInput');
  protected readonly isDragging = signal(false);
  protected readonly queue = signal<QueuedUploadFile[]>([]);
  protected readonly activeBatchUpload = signal(false);
  protected readonly validFileCount = computed(
    () => this.queue().filter((file) => file.status !== 'rejected').length,
  );
  protected readonly rejectedFileCount = computed(
    () => this.queue().filter((file) => file.status === 'rejected').length,
  );
  protected readonly hasQueuedFiles = computed(() =>
    this.queue().some((file) => file.status === 'queued'),
  );
  protected readonly isUploading = computed(
    () => this.activeBatchUpload() || this.queue().some((file) => file.status === 'uploading'),
  );
  protected readonly canUpload = computed(() => this.showUploadAction());
  protected readonly totalSizeLabel = computed(() => {
    const totalBytes = this.queue().reduce((total, file) => total + file.size, 0);
    return `${formatFileSize(totalBytes)} total`;
  });
  protected readonly containerClasses = computed(() => (this.compact() ? 'gap-3' : 'gap-4'));
  protected readonly dropZoneClasses = computed(() => {
    const classes = [this.compact() ? 'rounded-2xl p-4' : 'rounded-[2rem] p-6'];

    if (!this.disabled()) {
      classes.push('cursor-pointer');
    }

    if (this.isDragging()) {
      classes.push('border-primary', 'bg-primary/5');
    }

    if (this.disabled()) {
      classes.push('opacity-60');
    }

    return classes.join(' ');
  });
  protected readonly dropZoneIconClasses = computed(() =>
    this.compact() ? 'size-12 rounded-xl text-3xl' : 'size-16 rounded-2xl text-4xl',
  );
  protected readonly queuePanelClasses = computed(() =>
    this.compact() ? 'rounded-2xl p-3' : 'rounded-[1.5rem] p-4',
  );
  protected readonly queueItemClasses = computed(() =>
    this.compact() ? 'rounded-xl px-3 py-2.5' : 'rounded-2xl px-4 py-3',
  );

  protected async onFileInputChange(event: Event): Promise<void> {
    if (this.disabled()) {
      return;
    }

    const input = event.target as HTMLInputElement;
    await this.addResolvedFiles(await resolveFilesFromInput(input.files));
    input.value = '';
  }

  protected openFilePicker(): void {
    if (this.disabled()) {
      return;
    }

    this.fileInput().nativeElement.click();
  }

  protected onDragEnter(event: DragEvent): void {
    if (this.disabled()) {
      return;
    }

    event.preventDefault();
    this.isDragging.set(true);
  }

  protected onDragOver(event: DragEvent): void {
    if (this.disabled()) {
      return;
    }

    event.preventDefault();
    this.isDragging.set(true);
  }

  protected onDragLeave(event: DragEvent): void {
    if (this.disabled()) {
      return;
    }

    event.preventDefault();
    const currentTarget = event.currentTarget as HTMLElement | null;
    const relatedTarget = event.relatedTarget as Node | null;

    if (currentTarget && relatedTarget && currentTarget.contains(relatedTarget)) {
      return;
    }

    this.isDragging.set(false);
  }

  protected async onDrop(event: DragEvent): Promise<void> {
    if (this.disabled()) {
      return;
    }

    event.preventDefault();
    this.isDragging.set(false);

    if (!event.dataTransfer) {
      return;
    }

    await this.addResolvedFiles(
      await resolveFilesFromDropWithDirectories(event.dataTransfer, this.allowDirectories()),
    );
  }

  protected removeFile(fileId: string): void {
    this.queue.update((files) => files.filter((file) => file.id !== fileId));
    this.emitQueueChanged();
  }

  protected clearFiles(): void {
    if (this.isUploading()) {
      return;
    }

    this.queue.set([]);
    this.emitQueueChanged();
  }

  public resetQueue(): void {
    this.clearFiles();
  }

  protected startUpload(): void {
    if (this.disabled() || this.isUploading() || !this.canUpload()) {
      return;
    }

    const queuedFiles = this.queue().filter((file) => file.status === 'queued');
    if (!queuedFiles.length) {
      return;
    }

    if (this.getBatchMode() === 'all-files') {
      this.uploadQueuedFilesAsBatch(queuedFiles);
      return;
    }

    queuedFiles.forEach((file) => this.uploadSingleFile(file));
  }

  protected formatFileSize(bytes: number): string {
    return formatFileSize(bytes);
  }

  protected getStatusLabel(status: QueuedUploadFile['status']): string {
    switch (status) {
      case 'queued':
        return 'Queued';
      case 'uploading':
        return 'Uploading';
      case 'success':
        return 'Uploaded';
      case 'error':
        return 'Error';
      case 'rejected':
        return 'Rejected';
    }
  }

  protected getStatusIcon(status: QueuedUploadFile['status']): IconCode {
    switch (status) {
      case 'queued':
        return 'schedule';
      case 'uploading':
        return 'progress_activity';
      case 'success':
        return 'check_circle';
      case 'error':
        return 'error';
      case 'rejected':
        return 'warning';
    }
  }

  protected getStatusClass(status: QueuedUploadFile['status']): string {
    switch (status) {
      case 'queued':
        return 'text-base-content/50';
      case 'uploading':
        return 'text-primary';
      case 'success':
        return 'text-success';
      case 'error':
        return 'text-error';
      case 'rejected':
        return 'text-warning';
    }
  }

  private async addResolvedFiles(
    resolvedFiles: { file: File; relativePath: string | null }[],
  ): Promise<void> {
    if (!resolvedFiles.length) {
      return;
    }

    const nextFiles: QueuedUploadFile[] = [];
    let remainingSlots = this.getRemainingSlots();

    for (const resolvedFile of resolvedFiles) {
      const errorMessage = validateResolvedFile(resolvedFile, {
        accept: this.accept(),
        maxFileSizeBytes: this.maxFileSizeBytes(),
        remainingSlots,
      });

      if (!errorMessage && remainingSlots !== null) {
        remainingSlots -= 1;
      }

      nextFiles.push(
        createQueuedUploadFile(
          resolvedFile.file,
          resolvedFile.relativePath ?? resolvedFile.file.name,
          errorMessage ? 'rejected' : 'queued',
          errorMessage,
        ),
      );

      if (!this.multiple()) {
        break;
      }
    }

    this.queue.update((files) => [...files, ...nextFiles]);
    this.emitQueueChanged();

    if (this.startMode() === 'auto') {
      this.startUpload();
    }
  }

  private getRemainingSlots(): number | null {
    const limit = this.multiple() ? this.maxFiles() : 1;
    if (limit === null) {
      return null;
    }

    return limit - this.queue().filter((file) => file.status !== 'rejected').length;
  }

  private getBatchMode(): UploadBatchMode {
    return this.endpoint().batchMode ?? 'per-file';
  }

  private uploadSingleFile(file: QueuedUploadFile): void {
    this.updateFile(file.id, {
      status: 'uploading',
      progress: 0,
      errorMessage: null,
      response: null,
    });

    this.createUploadRequest([file])
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (event) => this.handleUploadEvent([file.id], event),
        error: (error) => {
          this.updateFile(file.id, {
            status: 'error',
            progress: 0,
            errorMessage: error?.message ?? 'Upload failed',
            response: null,
          });
          this.uploadFailed.emit({
            files: this.getFilesByIds([file.id]),
          });
          this.emitQueueChanged();
        },
      });
  }

  private uploadQueuedFilesAsBatch(files: QueuedUploadFile[]): void {
    this.activeBatchUpload.set(true);
    const fileIds = files.map((file) => file.id);

    fileIds.forEach((fileId) => {
      this.updateFile(fileId, {
        status: 'uploading',
        progress: 0,
        errorMessage: null,
        response: null,
      });
    });

    this.createUploadRequest(files)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (event) => this.handleUploadEvent(fileIds, event),
        error: (error) => {
          fileIds.forEach((fileId) => {
            this.updateFile(fileId, {
              status: 'error',
              progress: 0,
              errorMessage: error?.message ?? 'Upload failed',
              response: null,
            });
          });
          this.activeBatchUpload.set(false);
          this.uploadFailed.emit({
            files: this.getFilesByIds(fileIds),
          });
          this.emitQueueChanged();
        },
      });
  }

  private createUploadRequest(files: QueuedUploadFile[]) {
    return this.httpClient.request<unknown>(
      new HttpRequest(
        this.endpoint().method ?? 'POST',
        this.endpoint().url,
        buildUploadFormData(files, this.endpoint()),
        {
          reportProgress: true,
          withCredentials: true,
        },
      ),
    );
  }

  private handleUploadEvent(fileIds: string[], event: HttpEvent<unknown>): void {
    if (event.type === HttpEventType.UploadProgress) {
      const total = event.total ?? 0;
      const progress = total > 0 ? Math.round((event.loaded / total) * 100) : 0;
      fileIds.forEach((fileId) => {
        this.updateFile(fileId, {
          progress,
        });
      });
      this.emitQueueChanged();
      return;
    }

    if (event.type !== HttpEventType.Response) {
      return;
    }

    fileIds.forEach((fileId) => {
      this.updateFile(fileId, {
        status: 'success',
        progress: 100,
        errorMessage: null,
        response: event.body,
      });
    });

    if (this.getBatchMode() === 'all-files') {
      this.activeBatchUpload.set(false);
    }

    this.uploadCompleted.emit({
      files: this.getFilesByIds(fileIds),
    });
    this.emitQueueChanged();
  }

  private updateFile(fileId: string, changes: Partial<QueuedUploadFile>): void {
    this.queue.update((files) =>
      files.map((file) => (file.id === fileId ? { ...file, ...changes } : file)),
    );
  }

  private getFilesByIds(fileIds: string[]): QueuedUploadFile[] {
    const fileIdsSet = new Set(fileIds);
    return this.queue().filter((file) => fileIdsSet.has(file.id));
  }

  private emitQueueChanged(): void {
    this.queueChanged.emit([...this.queue()]);
  }
}
