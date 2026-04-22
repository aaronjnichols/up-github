import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { FileInput } from 'app/components/file-input/file-input';
import { Icon } from 'app/components/icon/icon';
import { DueDiligenceAoiMapEditor } from 'app/modules/dueDiligence/components/due-diligence-aoi-map-editor';
import {
  DueDiligenceAoiImportResult,
  DueDiligenceAoiImportService,
} from 'app/modules/dueDiligence/services/due-diligence-aoi-import.service';
import { type DueDiligenceAoiValidationResult } from 'app/modules/dueDiligence/utils/due-diligence-aoi-validation';

@Component({
  selector: 'app-due-diligence-aoi-card',
  imports: [Button, Card, DueDiligenceAoiMapEditor, FileInput, Icon],
  template: `
    <app-card title="AOI" classes="h-full" bodyClasses="gap-3 xl:gap-4">
      <div class="flex flex-col gap-3 xl:gap-4">
        <app-due-diligence-aoi-map-editor
          [importedFeatures]="importedPreviewFeatures()"
          (aoiSaved)="onDrawnAoiSaved($event)"
          (dirtyChanged)="onDrawnAoiDirtyChanged($event)"
          (featureChanged)="onDrawnFeatureChanged($event)"
          (validationChanged)="onDrawnValidationChanged($event)" />

        <div class="flex flex-wrap items-center gap-2">
          <app-button
            text="Draw Polygon"
            icon="shape_line"
            color="Primary"
            classes="btn-sm btn-outline"
            (click)="startPolygonDrawing()" />
          <app-button
            text="Draw Rectangle"
            icon="crop_square"
            color="Primary"
            classes="btn-sm btn-outline"
            (click)="startRectangleDrawing()" />
          <app-button
            text="Save AOI"
            icon="save"
            color="Primary"
            classes="btn-sm"
            [disabled]="!hasDrawnFeature() || isDrawnAoiTooLarge()"
            (click)="saveDrawnAoi()" />

          <div class="mx-1 hidden h-6 w-px bg-base-300 sm:block"></div>

          <app-file-input
            accept=".zip,.kml,.kmz"
            [multiple]="false"
            (fileSelected)="onUploadFilesSelected($event)" />

          <div class="mx-1 hidden h-6 w-px bg-base-300 sm:block"></div>

          <app-button
            text="Clear"
            icon="delete"
            color="Ghost"
            classes="btn-sm"
            [disabled]="!canClearActiveAoi()"
            (click)="clearActiveAoi()" />
        </div>

        @if (isImportingUpload()) {
          <div
            class="flex items-center gap-2 rounded-box border border-base-300 bg-base-100 px-3 py-2 text-sm">
            <app-icon iconCode="sync" class="animate-spin" />
            <span>Preparing AOI preview...</span>
          </div>
        }

        @if (uploadErrorMessage()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ uploadErrorMessage() }}</span>
          </div>
        }

        @if (drawnAoiValidationMessage()) {
          <div class="alert alert-error">
            <app-icon iconCode="error" />
            <span>{{ drawnAoiValidationMessage() }}</span>
          </div>
        }

        @if (uploadedAoi(); as importedAoi) {
          <div
            class="flex items-center gap-3 rounded-box border border-success bg-base-100 px-4 py-2.5 text-sm">
            <app-icon iconCode="check_circle" class="text-success" />
            <div class="min-w-0">
              <span class="font-medium">{{ importedAoi.sourceFile.name }}</span>
              <span class="ml-2 opacity-70">
                {{ formatBytes(importedAoi.sourceFile.size) }} &bull;
                {{ importedAoi.statusMessage }}
              </span>
            </div>
          </div>
        }

        @if (
          !uploadedAoi() &&
          !isImportingUpload() &&
          !uploadErrorMessage() &&
          !drawnAoiValidationMessage()
        ) {
          <div
            class="flex items-center gap-2 rounded-box border px-3 py-2 text-sm"
            [class.border-base-300]="statusTone() === 'default'"
            [class.border-warning]="statusTone() === 'warning'"
            [class.border-success]="statusTone() === 'success'"
            [class.text-warning]="statusTone() === 'warning'"
            [class.text-success]="statusTone() === 'success'">
            <app-icon [iconCode]="statusIcon()" />
            <span>{{ statusText() }}</span>
          </div>
        }
      </div>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAoiCard {
  private readonly aoiImportService = inject(DueDiligenceAoiImportService);

  /** Emitted when the active AOI files change. */
  readonly aoiFilesSelected = output<File[]>();

  protected readonly mapEditor = viewChild(DueDiligenceAoiMapEditor);
  protected readonly uploadInput = viewChild(FileInput);
  protected readonly drawnFile = signal<File | null>(null);
  protected readonly hasDrawnFeature = signal(false);
  protected readonly isDrawnAoiDirty = signal(false);
  protected readonly uploadedAoi = signal<DueDiligenceAoiImportResult | null>(null);
  protected readonly isImportingUpload = signal(false);
  protected readonly uploadErrorMessage = signal('');
  protected readonly drawnAoiValidation = signal<DueDiligenceAoiValidationResult | null>(null);
  protected readonly importedPreviewFeatures = computed(() => this.uploadedAoi()?.features ?? []);
  protected readonly isDrawnAoiTooLarge = computed(
    () => this.drawnAoiValidation()?.exceedsLimit ?? false,
  );
  protected readonly drawnAoiValidationMessage = computed(() =>
    this.isDrawnAoiTooLarge() ? this.drawnAoiValidation()!.message : '',
  );
  protected readonly canClearActiveAoi = computed(
    () =>
      this.uploadedAoi() !== null ||
      this.drawnFile() !== null ||
      this.hasDrawnFeature() ||
      this.isDrawnAoiDirty(),
  );
  protected readonly statusTone = computed(() => {
    if (this.uploadErrorMessage()) {
      return 'error';
    }

    if (this.isImportingUpload() || this.isDrawnAoiDirty()) {
      return 'warning';
    }

    if (this.uploadedAoi() || this.drawnFile()) {
      return 'success';
    }

    return 'default';
  });
  protected readonly statusIcon = computed(() => {
    if (this.uploadErrorMessage()) {
      return 'error';
    }

    if (this.isImportingUpload()) {
      return 'sync';
    }

    if (this.isDrawnAoiDirty()) {
      return 'warning';
    }

    if (this.uploadedAoi() || this.drawnFile()) {
      return 'check_circle';
    }

    return 'map';
  });
  protected readonly statusText = computed(() => {
    if (this.uploadErrorMessage()) {
      return this.uploadErrorMessage();
    }

    if (this.isImportingUpload()) {
      return 'Preparing AOI preview...';
    }

    if (this.uploadedAoi()) {
      return this.uploadedAoi()!.statusMessage;
    }

    if (this.isDrawnAoiDirty()) {
      return 'Unsaved changes. Save the AOI before submitting the request.';
    }

    if (this.drawnFile()) {
      return 'Saved AOI';
    }

    if (this.hasDrawnFeature()) {
      return 'AOI drawn. Save the AOI before submitting the request.';
    }

    return 'No AOI selected.';
  });

  reset() {
    this.uploadInput()?.reset();
    this.uploadedAoi.set(null);
    this.uploadErrorMessage.set('');
    this.isImportingUpload.set(false);
    this.drawnFile.set(null);
    this.hasDrawnFeature.set(false);
    this.isDrawnAoiDirty.set(false);
    this.drawnAoiValidation.set(null);
    this.mapEditor()?.reset();
    this.aoiFilesSelected.emit([]);
  }

  protected async onUploadFilesSelected(files: File[]) {
    const [file] = files ?? [];

    if (!file) {
      return;
    }

    this.isImportingUpload.set(true);
    this.uploadErrorMessage.set('');

    try {
      const importedAoi = await this.aoiImportService.importFile(file);
      this.clearDrawnState(false);
      this.uploadedAoi.set(importedAoi);
      this.isImportingUpload.set(false);
      this.aoiFilesSelected.emit([importedAoi.submissionFile]);
    } catch (error) {
      this.clearImportedAoi(false);
      this.clearDrawnState(false);
      this.aoiFilesSelected.emit([]);
      this.isImportingUpload.set(false);
      this.uploadErrorMessage.set(this.getImportErrorMessage(error));
    }
  }

  protected onDrawnAoiSaved(file: File) {
    this.uploadErrorMessage.set('');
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

  protected onDrawnValidationChanged(validation: DueDiligenceAoiValidationResult | null) {
    this.drawnAoiValidation.set(validation);
  }

  protected startPolygonDrawing() {
    if (this.uploadedAoi()) {
      this.clearImportedAoi(true);
    }

    this.mapEditor()?.startPolygonDrawing();
  }

  protected startRectangleDrawing() {
    if (this.uploadedAoi()) {
      this.clearImportedAoi(true);
    }

    this.mapEditor()?.startRectangleDrawing();
  }

  protected saveDrawnAoi() {
    this.mapEditor()?.saveAoi();
  }

  protected clearActiveAoi() {
    this.clearImportedAoi(false);
    this.clearDrawnState(false);
    this.aoiFilesSelected.emit([]);
  }

  protected formatBytes(bytes: number) {
    if (bytes < 1024) return `${bytes} B`;
    const kb = bytes / 1024;
    if (kb < 1024) return `${kb.toFixed(1)} KB`;
    const mb = kb / 1024;
    return `${mb.toFixed(1)} MB`;
  }

  private clearDrawnState(emitSelection: boolean) {
    this.mapEditor()?.clearAoi();
    this.drawnFile.set(null);
    this.hasDrawnFeature.set(false);
    this.isDrawnAoiDirty.set(false);
    this.drawnAoiValidation.set(null);

    if (emitSelection) {
      this.aoiFilesSelected.emit([]);
    }
  }

  private clearImportedAoi(emitSelection: boolean) {
    this.uploadInput()?.reset();
    this.uploadedAoi.set(null);
    this.uploadErrorMessage.set('');

    if (emitSelection) {
      this.aoiFilesSelected.emit([]);
    }
  }

  private getImportErrorMessage(error: unknown) {
    if (error instanceof Error && error.message) {
      return error.message;
    }

    return 'Unable to preview the uploaded AOI.';
  }
}
