import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';

@Component({
  selector: 'app-file-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <label class="flex cursor-pointer items-center rounded border border-base-300" for="fileInput">
      <span class="rounded-l border-r bg-base-100 px-4 py-2 font-medium">Choose Files</span>
      <span class="flex-1 rounded-r bg-base-100 px-4 py-2 text-base-content/60 hover:bg-base-200">{{
        displayText()
      }}</span>
      <input
        type="file"
        class="hidden"
        [attr.accept]="accept() || null"
        [multiple]="multiple()"
        (change)="onFileSelected($event)"
        id="fileInput" />
    </label>
  `,
})
export class FileInput {
  /** Accepted file extensions or MIME types for the file picker. */
  readonly accept = input('');

  /** Whether the file picker should allow selecting multiple files. */
  readonly multiple = input(true);

  /** Emitted when the selected files change. */
  readonly fileSelected = output<File[]>();

  protected readonly selectedFiles = signal<File[]>([]);

  protected readonly displayText = computed(() => {
    const count = this.selectedFiles().length;
    return count === 0 ? 'No files chosen' : `${count} file(s) selected`;
  });

  reset() {
    this.selectedFiles.set([]);
  }

  protected onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    if (input.files?.length) {
      const filesArray = Array.from(input.files);
      this.selectedFiles.set(filesArray);
      this.fileSelected.emit(filesArray);
      input.value = '';
    }
  }
}
