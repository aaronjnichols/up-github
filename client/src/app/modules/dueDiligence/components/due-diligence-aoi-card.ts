import { ChangeDetectionStrategy, Component, output, signal } from '@angular/core';
import { Card } from 'app/components/card/card';
import { FileInput } from 'app/components/file-input/file-input';
import { Icon } from 'app/components/icon/icon';

@Component({
  selector: 'app-due-diligence-aoi-card',
  imports: [Card, FileInput, Icon],
  template: `
    <app-card title="AOI File">
      <div class="flex flex-col gap-4">
        <div class="text-sm opacity-70">Upload the Area of Interest (AOI) file to process.</div>

        <app-file-input (fileSelected)="onAoiFilesSelected($event)" />

        <div>
          @for (file of selectedFiles(); track file.name) {
            <div
              class="mb-1 flex justify-between rounded border border-base-300 bg-base-200 px-2 py-1 text-xs">
              <div class="flex items-center gap-2">
                <div class="font-medium">{{ file.name }}</div>
                <span>-</span>
                <div class="opacity-70">{{ formatBytes(file.size) }}</div>
              </div>
              <button
                (click)="removeSelectedFile(file)"
                type="button"
                class="btn flex btn-circle btn-ghost btn-xs"
                title="Remove File">
                <app-icon
                  iconCode="close"
                  class="flex size-4! items-center justify-center text-xs!"
                  classList="block" />
              </button>
            </div>
          }
        </div>
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAoiCard {
  /** Emitted when a file is selected */
  readonly aoiFilesSelected = output<File[]>();

  selectedFiles = signal<File[]>([]);

  reset() {
    this.selectedFiles.set([]);
    this.aoiFilesSelected.emit([]);
  }

  protected onAoiFilesSelected(files: File[]) {
    this.selectedFiles.set(files);
    this.aoiFilesSelected.emit(files ?? []);
  }

  protected removeSelectedFile(fileToRemove: File) {
    const updatedFiles = this.selectedFiles().filter((file) => file.name !== fileToRemove.name);
    this.selectedFiles.set(updatedFiles);
    this.aoiFilesSelected.emit(updatedFiles);
  }

  protected formatBytes(bytes: number) {
    if (bytes < 1024) return `${bytes} B`;
    const kb = bytes / 1024;
    if (kb < 1024) return `${kb.toFixed(1)} KB`;
    const mb = kb / 1024;
    return `${mb.toFixed(1)} MB`;
  }
}
