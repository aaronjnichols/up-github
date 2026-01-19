import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Card } from 'app/components/card/card';
import { FileInput } from 'app/components/file-input/file-input';
import { InputText } from 'app/components/input-text/input-text';

@Component({
  selector: 'app-due-diligence-project-info-card',
  imports: [Card, FileInput, InputText, ReactiveFormsModule],
  template: `
    <app-card title="Project Information">
      <form class="grid grid-cols-1 gap-4 md:grid-cols-2" [formGroup]="form()">
        <app-input-text
          label="Project Name"
          placeholder="DUE DILIGENCE REPORT"
          [formControl]="form().controls.projectName" />
        <app-input-text
          label="Project Number"
          placeholder="TBD"
          [formControl]="form().controls.projectNumber" />
        <app-input-text
          label="Company Name"
          placeholder="ATWELL"
          [formControl]="form().controls.companyName" />
        <app-input-text label="Drawn By" placeholder="AI" [formControl]="form().controls.drawnBy" />

        <app-input-text
          label="Map Scale (0 = auto)"
          type="number"
          placeholder="0"
          [formControl]="form().controls.mapScale" />

        <div class="flex items-center gap-3">
          <input
            type="checkbox"
            class="toggle"
            [checked]="form().controls.includeReport.value"
            [disabled]="isSubmitting()"
            (change)="onToggleIncludeReport()" />
          <span class="text-sm">Include Report</span>
        </div>

        <div class="md:col-span-2">
          <div class="text-sm font-medium">Logo File</div>
          <div class="mt-2 flex flex-col gap-3">
            <app-file-input
              [fileCount]="logoFile() ? 1 : 0"
              (fileSelected)="onLogoFilesSelected($event)" />
            @if (logoFile(); as file) {
              <div class="rounded border border-base-300 bg-base-200 p-3 text-sm">
                <div class="font-medium">{{ file.name }}</div>
                <div class="opacity-70">{{ formatBytes(file.size) }}</div>
              </div>
            }
          </div>
        </div>
      </form>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceProjectInfoCard {
  /** The form group for project information */
  readonly form = input.required<
    FormGroup<{
      projectName: FormControl<string>;
      projectNumber: FormControl<string>;
      companyName: FormControl<string>;
      drawnBy: FormControl<string>;
      mapScale: FormControl<string>;
      includeReport: FormControl<boolean>;
    }>
  >();

  /** The selected logo file */
  readonly logoFile = input<File | null>(null);

  /** Whether the form is currently submitting */
  readonly isSubmitting = input(false);

  /** Emitted when a logo file is selected */
  readonly logoFileSelected = output<File | null>();

  /** Emitted when "Include Report" is toggled */
  readonly includeReportToggled = output<void>();

  protected onLogoFilesSelected(files: File[]) {
    this.logoFileSelected.emit(files[0] ?? null);
  }

  protected onToggleIncludeReport() {
    this.includeReportToggled.emit();
  }

  protected formatBytes(bytes: number) {
    if (bytes < 1024) return `${bytes} B`;
    const kb = bytes / 1024;
    if (kb < 1024) return `${kb.toFixed(1)} KB`;
    const mb = kb / 1024;
    return `${mb.toFixed(1)} MB`;
  }
}
