import { ChangeDetectionStrategy, Component, effect, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Card } from 'app/components/card/card';
import { DropDown } from 'app/components/dropdown/dropdown';
import { InputText } from 'app/components/input-text/input-text';
import { map, startWith } from 'rxjs';

export type DueDiligenceProjectInfo = {
  projectName: string;
  projectNumber: string;
  companyName: string;
  drawnBy: string;
  mapScale: string;
  includeReport: boolean;
};

@Component({
  selector: 'app-due-diligence-project-info-card',
  imports: [Card, DropDown, InputText, ReactiveFormsModule],
  template: `
    <app-card title="Project Information">
      <form class="grid grid-cols-1 gap-4 md:grid-cols-2" [formGroup]="form">
        <app-input-text
          label="Project Name"
          placeholder="DUE DILIGENCE REPORT"
          [formControl]="form.controls.projectName" />
        <app-input-text
          label="Project Number"
          placeholder="TBD"
          [formControl]="form.controls.projectNumber" />
        <div class="flex flex-col">
          <label class="text-sm font-medium" for="companyName">Company Name</label>
          <app-dropdown
            id="companyName"
            class="mt-1"
            [items]="companyOptions"
            [selectedItem]="form.controls.companyName.value"
            [disabled]="companyOptions.length === 1"
            (selectionChange)="onCompanyNameChanged($event)" />
        </div>
        <app-input-text label="Drawn By" placeholder="AI" [formControl]="form.controls.drawnBy" />
        <app-input-text
          label="Map Scale (1&quot; = X', 0 = auto)"
          type="number"
          placeholder="0"
          [formControl]="form.controls.mapScale"
          (focusout)="commitMapScale()"
          (keydown.enter)="commitMapScale()" />
        <div class="flex items-center gap-3">
          <input type="checkbox" class="toggle" [formControl]="form.controls.includeReport" />
          <span class="text-sm">Include Report</span>
        </div>
      </form>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceProjectInfoCard {
  private readonly fb = inject(FormBuilder);

  /** Whether the form is currently submitting */
  readonly isSubmitting = input(false);

  protected readonly companyOptions = ['Atwell'];
  private readonly initialFormValue: DueDiligenceProjectInfo = {
    projectName: '',
    projectNumber: '',
    companyName: 'Atwell',
    drawnBy: '',
    mapScale: '0',
    includeReport: true,
  };

  protected readonly form = this.fb.group({
    projectName: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    projectNumber: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    companyName: this.fb.control('Atwell', {
      validators: [Validators.required],
      nonNullable: true,
    }),
    drawnBy: this.fb.control('', { validators: [Validators.required], nonNullable: true }),
    mapScale: this.fb.control('0', { validators: [Validators.required], nonNullable: true }),
    includeReport: this.fb.control(true, { nonNullable: true }),
  });
  /** The current form value as a signal */
  readonly value = toSignal(
    this.form.valueChanges.pipe(
      startWith(this.form.getRawValue()),
      map(() => this.form.getRawValue()),
    ),
    { initialValue: this.form.getRawValue() },
  );
  /** The form validity as a signal */
  readonly valid = toSignal(
    this.form.statusChanges.pipe(
      startWith(this.form.status),
      map((status) => status === 'VALID'),
    ),
    { initialValue: this.form.valid },
  );

  constructor() {
    effect(() => {
      if (this.isSubmitting()) {
        this.form.disable();
      } else {
        this.form.enable();
      }
    });
  }

  reset() {
    this.form.reset(this.initialFormValue);
  }

  protected onCompanyNameChanged(companyName: string) {
    this.form.controls.companyName.setValue(companyName);
  }

  protected commitMapScale() {
    const mapScale = this.normalizeMapScale(this.form.controls.mapScale.value);
    this.form.controls.mapScale.setValue(mapScale);
  }

  private normalizeMapScale(value: string) {
    const parsed = Number.parseInt(value.trim(), 10);
    return Number.isFinite(parsed) && parsed > 0 ? parsed.toString() : '0';
  }
}
