import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-file-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <label class="flex cursor-pointer items-center rounded border border-base-300" for="fileInput">
      <span class="rounded-l border-r bg-base-100 px-4 py-2 font-medium">Choose Files</span>
      <span class="flex-1 rounded-r bg-base-100 px-4 py-2 text-base-content/60 hover:bg-base-200">{{
        displayText()
      }}</span>
      <input type="file" class="hidden" multiple (change)="onFileSelected($event)" id="fileInput" />
    </label>
  `,
})
export class FileInput {
  fileCount = input<number>();

  fileSelected = output<File[]>();

  displayText = computed(() => {
    const count = this.fileCount();
    return count === 0 ? 'No files chosen' : `${count} file(s) selected`;
  });

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    if (input.files?.length) {
      const filesArray = Array.from(input.files);
      this.fileSelected.emit(filesArray);
      input.value = '';
    }
  }
}
