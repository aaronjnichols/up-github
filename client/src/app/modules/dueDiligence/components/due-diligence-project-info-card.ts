import { ChangeDetectionStrategy, Component, computed, effect, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Card } from 'app/components/card/card';
import { DropDown } from 'app/components/dropdown/dropdown';
import { InputText } from 'app/components/input-text/input-text';
import { map, startWith } from 'rxjs';
import { DueDiligenceReportPromptProfileSummaryViewModel } from '../viewmodels/due-diligence-report-prompt-profile';

export type DueDiligenceProjectInfo = {
  projectName: string;
  projectNumber: string;
  companyName: string;
  drawnBy: string;
  mapScale: string;
  includeReport: boolean;
  promptProfileId: number | null;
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
        @if (value().includeReport) {
          <div class="flex flex-col md:col-span-2">
            <label class="text-sm font-medium" for="promptProfile">Report Template</label>
            <app-dropdown
              id="promptProfile"
              class="mt-1"
              placeholder="Select report template"
              [items]="promptProfiles()"
              [selectedItem]="selectedPromptProfile()"
              [trackBy]="trackPromptProfile"
              [disabled]="isSubmitting() || promptProfiles().length === 0"
              (selectionChange)="onPromptProfileChanged($event)">
              <ng-template #selected let-profile>
                <span>{{ profile.name }}</span>
              </ng-template>
              <ng-template #item let-profile>
                <span class="flex flex-col px-3 py-2">
                  <span class="font-medium">{{ profile.name }}</span>
                  <span class="text-xs opacity-60">{{ profile.description }}</span>
                </span>
              </ng-template>
            </app-dropdown>
            @if (promptProfiles().length === 0) {
              <div class="mt-1 text-xs text-warning">
                No complete report templates are available.
              </div>
            }
          </div>
        }
      </form>
    </app-card>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceProjectInfoCard {
  private readonly fb = inject(FormBuilder);

  /** Whether the form is currently submitting */
  readonly isSubmitting = input(false);

  /** Available report prompt profiles. */
  readonly promptProfiles = input<DueDiligenceReportPromptProfileSummaryViewModel[]>([]);

  protected readonly companyOptions = ['Atwell'];
  private readonly initialFormValue: DueDiligenceProjectInfo = {
    projectName: '',
    projectNumber: '',
    companyName: 'Atwell',
    drawnBy: '',
    mapScale: '0',
    includeReport: true,
    promptProfileId: null,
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
    promptProfileId: this.fb.control<number | null>(null),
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
  protected readonly selectedPromptProfile = computed(() => {
    const promptProfileId = this.value().promptProfileId;
    return this.promptProfiles().find((profile) => profile.id === promptProfileId) ?? null;
  });
  protected readonly trackPromptProfile = (
    index: number,
    profile: DueDiligenceReportPromptProfileSummaryViewModel,
  ) => profile.id;

  constructor() {
    effect(() => {
      if (this.isSubmitting()) {
        this.form.disable({ emitEvent: false });
      } else {
        this.form.enable({ emitEvent: false });
      }
    });
    effect(() => {
      const profiles = this.promptProfiles();
      const includeReport = this.value().includeReport;
      const selectedId = this.value().promptProfileId;
      if (!includeReport) {
        return;
      }
      if (profiles.length === 0) {
        if (selectedId !== null) {
          this.form.controls.promptProfileId.setValue(null);
        }
        return;
      }
      if (selectedId === null || !profiles.some((profile) => profile.id === selectedId)) {
        const defaultProfile =
          profiles.find((profile) => profile.code === 'DEFAULT') ?? profiles[0];
        this.form.controls.promptProfileId.setValue(defaultProfile.id);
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

  protected onPromptProfileChanged(profile: DueDiligenceReportPromptProfileSummaryViewModel) {
    this.form.controls.promptProfileId.setValue(profile.id);
  }

  private normalizeMapScale(value: string) {
    const parsed = Number.parseInt(value.trim(), 10);
    return Number.isFinite(parsed) && parsed > 0 ? parsed.toString() : '0';
  }
}
