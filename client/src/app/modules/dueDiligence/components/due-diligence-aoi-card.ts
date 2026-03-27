import {
  ChangeDetectionStrategy,
  Component,
  computed,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { FileInput } from 'app/components/file-input/file-input';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { DueDiligenceAoiMapEditor } from 'app/modules/dueDiligence/components/due-diligence-aoi-map-editor';

export type DueDiligenceAoiSourceMode = 'draw' | 'upload';

@Component({
  selector: 'app-due-diligence-aoi-card',
  imports: [Button, Card, DueDiligenceAoiMapEditor, FileInput, Icon, Modal],
  template: `
    <app-card title="AOI" classes="h-full">
      <div class="flex flex-col gap-4">
        <div class="text-sm opacity-70">
          Draw an AOI on the map or upload an existing shapefile bundle.
        </div>

        <div class="grid grid-cols-2 gap-2 rounded-box bg-base-200 p-1">
          <button
            type="button"
            class="rounded-box px-4 py-2 text-sm font-medium transition"
            [class.bg-base-100]="sourceMode() === 'draw'"
            [class.shadow-sm]="sourceMode() === 'draw'"
            [class.text-primary]="sourceMode() === 'draw'"
            (click)="requestSourceChange('draw')">
            Draw AOI
          </button>
          <button
            type="button"
            class="rounded-box px-4 py-2 text-sm font-medium transition"
            [class.bg-base-100]="sourceMode() === 'upload'"
            [class.shadow-sm]="sourceMode() === 'upload'"
            [class.text-primary]="sourceMode() === 'upload'"
            (click)="requestSourceChange('upload')">
            Upload Files
          </button>
        </div>

        @if (sourceMode() === 'draw') {
          <app-due-diligence-aoi-map-editor
            (aoiSaved)="onDrawnAoiSaved($event)"
            (dirtyChanged)="onDrawnAoiDirtyChanged($event)"
            (featureChanged)="onDrawnFeatureChanged($event)" />

          <div class="flex flex-wrap gap-2">
            <app-button
              text="Draw Polygon"
              icon="shape_line"
              color="Primary"
              classes="btn-sm"
              (click)="startPolygonDrawing()" />
            <app-button
              text="Draw Rectangle"
              icon="crop_square"
              color="Secondary"
              classes="btn-sm"
              (click)="startRectangleDrawing()" />
            <app-button
              text="Clear"
              icon="delete"
              color="Ghost"
              classes="btn-sm"
              [disabled]="!hasDrawnFeature()"
              (click)="clearDrawnAoi()" />
            <app-button
              text="Save AOI"
              icon="save"
              color="Primary"
              classes="btn-sm"
              [disabled]="!hasDrawnFeature()"
              (click)="saveDrawnAoi()" />
          </div>

          <div
            class="flex items-center gap-3 rounded-box border bg-base-200 px-4 py-3 text-sm"
            [class.border-warning]="isDrawnAoiDirty()"
            [class.border-success]="!isDrawnAoiDirty() && !!drawnFile()"
            [class.border-base-300]="!isDrawnAoiDirty() && !drawnFile()"
            [class.text-warning]="isDrawnAoiDirty()"
            [class.text-success]="!isDrawnAoiDirty() && !!drawnFile()">
            <app-icon [iconCode]="drawStatusIcon()" />
            <span>{{ drawStatusText() }}</span>
          </div>
        } @else {
          <app-file-input (fileSelected)="onUploadFilesSelected($event)" />

          <div class="flex flex-col gap-2">
            @for (file of uploadFiles(); track file.name) {
              <div
                class="flex justify-between rounded border border-base-300 bg-base-200 px-3 py-2 text-sm">
                <div class="flex items-center gap-2">
                  <div class="font-medium">{{ file.name }}</div>
                  <span class="opacity-50">-</span>
                  <div class="opacity-70">{{ formatBytes(file.size) }}</div>
                </div>
                <button
                  type="button"
                  class="btn btn-circle btn-ghost btn-xs"
                  title="Remove File"
                  (click)="removeSelectedFile(file)">
                  <app-icon iconCode="close" class="text-xs!" classList="block" />
                </button>
              </div>
            }
          </div>
        }
      </div>
    </app-card>

    <app-modal [(visible)]="showReplaceSourceModal" title="Replace AOI" width="Small">
      <div class="text-sm opacity-80">
        Switching AOI sources will clear the current AOI selection. Continue?
      </div>
      <ng-template #footer>
        <div class="flex justify-end gap-2">
          <app-button text="Cancel" color="Ghost" classes="btn-sm" (click)="cancelSourceChange()" />
          <app-button
            text="Replace AOI"
            color="Primary"
            classes="btn-sm"
            (click)="confirmSourceChange()" />
        </div>
      </ng-template>
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAoiCard {
  /** Emitted when the active AOI files change. */
  readonly aoiFilesSelected = output<File[]>();

  protected readonly mapEditor = viewChild(DueDiligenceAoiMapEditor);
  protected readonly sourceMode = signal<DueDiligenceAoiSourceMode>('draw');
  protected readonly uploadFiles = signal<File[]>([]);
  protected readonly drawnFile = signal<File | null>(null);
  protected readonly hasDrawnFeature = signal(false);
  protected readonly isDrawnAoiDirty = signal(false);
  protected readonly showReplaceSourceModal = signal(false);
  protected readonly pendingSourceMode = signal<DueDiligenceAoiSourceMode | null>(null);
  protected readonly hasActiveAoi = computed(
    () =>
      this.uploadFiles().length > 0 ||
      this.drawnFile() !== null ||
      this.hasDrawnFeature() ||
      this.isDrawnAoiDirty(),
  );
  protected readonly drawStatusIcon = computed(() => {
    if (this.isDrawnAoiDirty()) {
      return 'warning';
    }

    return this.drawnFile() ? 'check_circle' : 'polyline';
  });
  protected readonly drawStatusText = computed(() => {
    if (this.isDrawnAoiDirty()) {
      return 'Unsaved changes. Save the AOI before submitting the request.';
    }

    if (this.drawnFile()) {
      return `Saved as ${this.drawnFile()!.name}.`;
    }

    return 'No AOI saved.';
  });

  reset() {
    this.sourceMode.set('draw');
    this.uploadFiles.set([]);
    this.drawnFile.set(null);
    this.hasDrawnFeature.set(false);
    this.isDrawnAoiDirty.set(false);
    this.showReplaceSourceModal.set(false);
    this.pendingSourceMode.set(null);
    this.mapEditor()?.reset();
    this.aoiFilesSelected.emit([]);
  }

  protected requestSourceChange(mode: DueDiligenceAoiSourceMode) {
    if (mode === this.sourceMode()) {
      return;
    }

    if (this.hasActiveAoi()) {
      this.pendingSourceMode.set(mode);
      this.showReplaceSourceModal.set(true);
      return;
    }

    this.sourceMode.set(mode);
  }

  protected confirmSourceChange() {
    const nextSourceMode = this.pendingSourceMode();

    if (!nextSourceMode) {
      return;
    }

    this.clearActiveAoi();
    this.sourceMode.set(nextSourceMode);
    this.pendingSourceMode.set(null);
    this.showReplaceSourceModal.set(false);
  }

  protected cancelSourceChange() {
    this.pendingSourceMode.set(null);
    this.showReplaceSourceModal.set(false);
  }

  protected onUploadFilesSelected(files: File[]) {
    this.uploadFiles.set(files ?? []);
    this.aoiFilesSelected.emit(files ?? []);
  }

  protected onDrawnAoiSaved(file: File) {
    this.drawnFile.set(file);
    this.isDrawnAoiDirty.set(false);
    this.aoiFilesSelected.emit([file]);
  }

  protected onDrawnAoiDirtyChanged(isDirty: boolean) {
    this.isDrawnAoiDirty.set(isDirty);

    if (isDirty && this.drawnFile()) {
      this.aoiFilesSelected.emit([]);
    }
  }

  protected onDrawnFeatureChanged(hasFeature: boolean) {
    this.hasDrawnFeature.set(hasFeature);
  }

  protected startPolygonDrawing() {
    this.mapEditor()?.startPolygonDrawing();
  }

  protected startRectangleDrawing() {
    this.mapEditor()?.startRectangleDrawing();
  }

  protected saveDrawnAoi() {
    this.mapEditor()?.saveAoi();
  }

  protected clearDrawnAoi() {
    this.mapEditor()?.clearAoi();
    this.drawnFile.set(null);
    this.hasDrawnFeature.set(false);
    this.isDrawnAoiDirty.set(false);
    this.aoiFilesSelected.emit([]);
  }

  protected removeSelectedFile(fileToRemove: File) {
    const updatedFiles = this.uploadFiles().filter((file) => file.name !== fileToRemove.name);
    this.uploadFiles.set(updatedFiles);
    this.aoiFilesSelected.emit(updatedFiles);
  }

  protected formatBytes(bytes: number) {
    if (bytes < 1024) return `${bytes} B`;
    const kb = bytes / 1024;
    if (kb < 1024) return `${kb.toFixed(1)} KB`;
    const mb = kb / 1024;
    return `${mb.toFixed(1)} MB`;
  }

  private clearActiveAoi() {
    this.uploadFiles.set([]);
    this.drawnFile.set(null);
    this.hasDrawnFeature.set(false);
    this.isDrawnAoiDirty.set(false);
    this.mapEditor()?.reset();
    this.aoiFilesSelected.emit([]);
  }
}
