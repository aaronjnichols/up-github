import { ChangeDetectionStrategy, Component, effect, inject, input, output } from '@angular/core';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Button } from 'app/components/button/button';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { DashboardViewModel } from '../../../dataDashboards/viewmodels';

type DashboardFormModel = {
  name: FormControl<string>;
  description: FormControl<string>;
  isPublic: FormControl<boolean>;
};

export type DashboardFormValue = {
  name: string;
  description: string;
  isPublic: boolean;
};

@Component({
  selector: 'app-dashboard-form',
  imports: [ReactiveFormsModule, Button, InputText, Modal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      title="{{ isEditing() ? 'Edit' : 'Add' }} Dashboard"
      width="Medium">
      @if (isOpen()) {
        <form
          [formGroup]="dashboardForm"
          (ngSubmit)="onSubmit()"
          class="my-4 flex flex-col space-y-4">
          <app-input-text [formControl]="nameControl()" label="Name" placeholder="Dashboard name" />

          <app-input-text
            [formControl]="descriptionControl()"
            label="Description"
            placeholder="Dashboard description" />

          <div class="form-control">
            <label class="label cursor-pointer">
              <span class="label-text">Is Visible</span>
              <input
                type="checkbox"
                [formControl]="isPublicControl()"
                class="checkbox checkbox-primary" />
            </label>
          </div>

          <div class="mt-6 flex justify-end gap-2">
            <app-button text="Cancel" color="Secondary" type="button" (click)="onCancel()" />
            <app-button
              text="Save"
              color="Primary"
              type="submit"
              [disabled]="dashboardForm.invalid" />
          </div>
        </form>
      }
    </app-modal>
  `,
})
export class DashboardFormComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  /** Whether the modal is open */
  readonly isOpen = input.required<boolean>();
  /** Whether we're editing or adding */
  readonly isEditing = input<boolean>(false);
  /** Dashboard data when editing */
  readonly dashboard = input<DashboardViewModel | null>(null);

  /** Emitted when form is submitted with dashboard data */
  readonly save = output<DashboardFormValue>();
  /** Emitted when dialog should close */
  readonly closeDialog = output<void>();

  protected readonly dashboardForm = this.fb.group<DashboardFormModel>({
    name: this.fb.control('', Validators.required),
    description: this.fb.control(''),
    isPublic: this.fb.control(false),
  });

  constructor() {
    effect(() => {
      const dashboard = this.dashboard();
      if (dashboard) {
        this.createFormWithData(dashboard);
      } else {
        this.createEmptyForm();
      }
    });
  }

  protected readonly nameControl = () => this.getFormControl('name');
  protected readonly descriptionControl = () => this.getFormControl('description');
  protected readonly isPublicControl = () => this.getFormControl('isPublic');

  protected onSubmit(): void {
    if (this.dashboardForm.invalid) return;
    this.save.emit(this.dashboardForm.getRawValue());
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }

  private createEmptyForm() {
    this.dashboardForm.reset({
      name: '',
      description: '',
      isPublic: false,
    });
    return this.dashboardForm;
  }

  private createFormWithData(dashboard: DashboardViewModel) {
    this.dashboardForm.patchValue({
      name: dashboard.name,
      description: dashboard.description || '',
      isPublic: dashboard.isPublic,
    });
    return this.dashboardForm;
  }

  private getFormControl(name: keyof DashboardFormModel) {
    return this.dashboardForm.controls[name];
  }
}
