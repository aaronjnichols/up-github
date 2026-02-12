import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
} from '@angular/core';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Button } from 'app/components/button/button';
import { DropDown } from 'app/components/dropdown/dropdown';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { DashboardViewModel } from '../../../dataDashboards/viewmodels';

type DashboardFormModel = {
  name: FormControl<string>;
  description: FormControl<string>;
  isPublic: FormControl<boolean>;
  columnCount: FormControl<number>;
  showDateRangePicker: FormControl<boolean>;
};

export type DashboardFormValue = {
  name: string;
  description: string;
  isPublic: boolean;
  columnCount: number;
  showDateRangePicker: boolean;
};

@Component({
  selector: 'app-dashboard-form',
  imports: [ReactiveFormsModule, Button, DropDown, InputText, Modal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      title="{{ isEditing() ? 'Edit' : 'Add' }} Dashboard"
      width="Medium">
      @if (isOpen()) {
        <form
          id="dashboardForm"
          [formGroup]="dashboardForm"
          (ngSubmit)="onSubmit()"
          class="flex flex-col space-y-4">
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

          <div class="form-control">
            <label class="label cursor-pointer">
              <span class="label-text">Show Date Picker</span>
              <input
                type="checkbox"
                [formControl]="showDateRangePickerControl()"
                class="checkbox checkbox-primary" />
            </label>
          </div>

          <div>
            <label class="label" for="column-count-dropdown">Column Count</label>
            <app-dropdown
              id="column-count-dropdown"
              [items]="columnCountOptions()"
              [filterFn]="filterColumnCount"
              [trackBy]="trackColumnCount"
              [selectedItem]="getSelectedColumnCount()"
              (selectionChange)="onColumnCountSelected($event)"
              placeholder="Select column count">
              <ng-template #selected let-item>
                <div>{{ item.label }}</div>
              </ng-template>
              <ng-template #item let-option>
                <div class="px-4 py-3">{{ option.label }}</div>
              </ng-template>
            </app-dropdown>
          </div>

          <ng-template #footer>
            <div class="mt-6 flex w-full items-center justify-between">
              <div>
                @if (isEditing() && dashboard()) {
                  <app-button
                    text="Delete"
                    classes="btn-ghost"
                    color="Error"
                    type="button"
                    icon="delete"
                    (click)="onDelete()" />
                }
              </div>
              <div class="flex gap-2">
                <app-button
                  text="Cancel"
                  classes="btn-soft"
                  color="Secondary"
                  type="button"
                  (click)="onCancel()" />
                <app-button
                  text="Save"
                  color="Primary"
                  type="submit"
                  form="dashboardForm"
                  [disabled]="dashboardForm.invalid" />
              </div>
            </div>
          </ng-template>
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
  /** Emitted when the item is deleted */
  readonly delete = output<DashboardViewModel>();
  /** Emitted when dialog should close */
  readonly closeDialog = output<void>();

  protected readonly columnCountOptions = computed(() => [
    { label: '1 Column', value: 1 },
    { label: '2 Columns', value: 2 },
    { label: '3 Columns', value: 3 },
    { label: '4 Columns', value: 4 },
    { label: '5 Columns', value: 5 },
    { label: '6 Columns', value: 6 },
  ]);

  protected readonly dashboardForm = this.fb.group<DashboardFormModel>({
    name: this.fb.control('', Validators.required),
    description: this.fb.control(''),
    isPublic: this.fb.control(false),
    columnCount: this.fb.control(2),
    showDateRangePicker: this.fb.control(true),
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
  protected readonly columnCountControl = () => this.getFormControl('columnCount');
  protected readonly showDateRangePickerControl = () => this.getFormControl('showDateRangePicker');

  protected onSubmit(): void {
    if (this.dashboardForm.invalid) return;
    this.save.emit(this.dashboardForm.getRawValue());
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }

  protected onDelete(): void {
    const dashboard = this.dashboard();
    if (dashboard) {
      this.delete.emit(dashboard);
    }
  }

  protected readonly filterColumnCount = (
    option: { label: string; value: number },
    filterText: string,
  ): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackColumnCount = (
    index: number,
    option: { label: string; value: number },
  ): number => {
    return option.value;
  };

  protected getSelectedColumnCount(): { label: string; value: number } | null {
    const value = this.columnCountControl().value;
    return this.columnCountOptions().find((o) => o.value === value) ?? null;
  }

  protected onColumnCountSelected(option: { label: string; value: number }): void {
    (this.columnCountControl() as FormControl<number>).patchValue(option.value);
  }

  private createEmptyForm() {
    this.dashboardForm.reset({
      name: '',
      description: '',
      isPublic: false,
      columnCount: 2,
      showDateRangePicker: true,
    });
    return this.dashboardForm;
  }

  private createFormWithData(dashboard: DashboardViewModel) {
    this.dashboardForm.patchValue({
      name: dashboard.name,
      description: dashboard.description || '',
      isPublic: dashboard.isPublic,
      columnCount: dashboard.columnCount || 2,
      showDateRangePicker: dashboard.showDateRangePicker ?? true,
    });
    return this.dashboardForm;
  }

  private getFormControl(name: keyof DashboardFormModel) {
    return this.dashboardForm.controls[name];
  }
}
