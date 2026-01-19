import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Card } from 'app/components/card/card';
import { FileInput } from 'app/components/file-input/file-input';

@Component({
  selector: 'app-due-diligence-aoi-card',
  imports: [Card, FileInput],
  template: `
    <app-card title="AOI File">
      <div class="flex flex-col gap-4">
        <div class="text-sm opacity-70">Upload the Area of Interest (AOI) file to process.</div>

        <app-file-input
          [fileCount]="aoiFile() ? 1 : 0"
          (fileSelected)="onAoiFilesSelected($event)" />

        @if (aoiFile(); as file) {
          <div class="rounded border border-base-300 bg-base-200 p-3 text-sm">
            <div class="font-medium">{{ file.name }}</div>
            <div class="opacity-70">{{ formatBytes(file.size) }}</div>
          </div>
        }
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAoiCard {
  /** The selected AOI file */
  readonly aoiFile = input<File | null>(null);

  /** Emitted when a file is selected */
  readonly aoiFileSelected = output<File | null>();

  protected onAoiFilesSelected(files: File[]) {
    this.aoiFileSelected.emit(files[0] ?? null);
  }

  protected formatBytes(bytes: number) {
    if (bytes < 1024) return `${bytes} B`;
    const kb = bytes / 1024;
    if (kb < 1024) return `${kb.toFixed(1)} KB`;
    const mb = kb / 1024;
    return `${mb.toFixed(1)} MB`;
  }
}
