import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-file-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <label
      class="flex items-center border rounded cursor-pointer hover:bg-base-200"
      for="fileInput"
    >
      <span class="px-4 py-2 font-medium bg-base-300 rounded-l border-r">Choose Files</span>
      <span class="px-4 py-2 flex-1 text-base-content/60">{{ displayText() }}</span>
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
