import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  output,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DropDown } from 'app/components/dropdown/dropdown';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import {
  DocumentGroupSecurityGroupResponse,
  DocumentGroupSecurityGroupSubmission,
} from '../../viewmodels/document-group-security.viewmodel';

type SelectOption = {
  value: string;
  label: string;
};

@Component({
  selector: 'app-document-group-security-modal',
  imports: [Button, Checkbox, DropDown, InputText, Modal, ReactiveFormsModule],
  template: `
    <app-modal
      [(visible)]="visible"
      [title]="group() ? 'Edit Security Group' : 'Add Security Group'"
      (closed)="onClose()">
      <form [formGroup]="groupForm" (ngSubmit)="onSubmit()" class="flex flex-col gap-4">
        <div>
          <label class="label" for="group-type-dropdown">Group Type</label>
          <app-dropdown
            id="group-type-dropdown"
            [items]="availableGroupTypeOptions()"
            [selectedItem]="selectedGroupType()"
            (selectionChange)="onGroupTypeChange($event)"
            placeholder="Select a group type">
            <ng-template #selected let-item>
              {{ item.label }}
            </ng-template>
            <ng-template #item let-item>
              <div class="px-4 py-2">{{ item.label }}</div>
            </ng-template>
          </app-dropdown>
        </div>

        @if (groupTypeValue() === 'AD') {
          <div>
            <app-input-text
              label="Security Group (AD Group Name)"
              formControlName="securityGroup"
              placeholder="e.g., AHI\\Domain Users" />
            <p class="mt-1 text-xs italic opacity-60">
              Multiple groups can be specified using the '|' character (e.g. GroupA|GroupB)
            </p>
          </div>
        } @else {
          <div>
            <app-input-text
              label="Security Group Name"
              formControlName="securityGroup"
              placeholder="e.g., Engineering - Dynamic Group" />
          </div>
          <div>
            <app-input-text
              label="Entra Group ID"
              formControlName="entraGroupId"
              placeholder="e.g., 00000000-0000-0000-0000-000000000000"
              required />
            <p class="mt-1 text-xs italic opacity-60">
              Multiple IDs can be specified using the '|' character
            </p>
          </div>
        }

        <app-input-text
          label="Description (Optional)"
          formControlName="description"
          placeholder="Brief description of this security group" />

        <app-checkbox
          label="Enabled"
          [checked]="groupForm.get('isEnabled')?.value ?? true"
          (checkedChange)="groupForm.patchValue({ isEnabled: $event })" />

        <div class="mt-4 flex justify-end gap-2">
          <app-button text="Cancel" color="Ghost" (click)="onClose()" />
          <app-button
            type="submit"
            [text]="group() ? 'Update' : 'Create'"
            color="Primary"
            [loading]="isSubmitting()"
            [disabled]="groupForm.invalid || isSubmitting()" />
        </div>
      </form>
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DocumentGroupSecurityModalComponent {
  private readonly fb = inject(FormBuilder);

  visible = model.required<boolean>();
  group = input<DocumentGroupSecurityGroupResponse | null>(null);
  existingTypes = input<string[]>([]);
  isSubmitting = input(false);

  save = output<DocumentGroupSecurityGroupSubmission>();

  readonly groupForm = this.fb.group({
    securityGroup: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', Validators.maxLength(500)],
    groupType: ['AD', Validators.required],
    entraGroupId: [''],
    isEnabled: [true],
  });

  protected readonly groupTypeValue = toSignal(this.groupForm.controls.groupType.valueChanges, {
    initialValue: this.groupForm.controls.groupType.value,
  });

  protected readonly availableGroupTypeOptions = computed(() => {
    const types = this.existingTypes();
    const editingGroup = this.group();

    return [
      { value: 'AD', label: 'Active Directory' },
      { value: 'EntraDynamic', label: 'Entra Dynamic Group' },
    ].filter((option) => {
      // If editing, allow the current group's type
      if (editingGroup && editingGroup.groupType === option.value) return true;
      // Otherwise, only show types that haven't been added yet
      return !types.includes(option.value);
    });
  });

  protected readonly selectedGroupType = computed(() => {
    const type = this.groupTypeValue();
    return this.availableGroupTypeOptions().find((o) => o.value === type) ?? null;
  });

  constructor() {
    effect(() => {
      const g = this.group();
      if (g) {
        this.groupForm.patchValue({
          securityGroup: g.securityGroup,
          description: g.description,
          groupType: g.groupType,
          entraGroupId: g.entraGroupId ?? '',
          isEnabled: g.isEnabled,
        });
      } else {
        const available = this.availableGroupTypeOptions();
        this.groupForm.reset({
          securityGroup: '',
          description: '',
          groupType: available.length > 0 ? (available[0].value as 'AD' | 'EntraDynamic') : 'AD',
          entraGroupId: '',
          isEnabled: true,
        });
      }
    });
  }

  onClose() {
    this.visible.set(false);
  }

  onSubmit() {
    if (this.groupForm.valid) {
      const val = this.groupForm.value;
      const groupType = val.groupType! as 'AD' | 'EntraDynamic';
      const submission: DocumentGroupSecurityGroupSubmission = {
        securityGroup: val.securityGroup!,
        description: val.description ?? null,
        groupType,
        entraGroupId: val.entraGroupId && groupType === 'EntraDynamic' ? val.entraGroupId : null,
        isEnabled: val.isEnabled!,
      };
      this.save.emit(submission);
    }
  }

  onGroupTypeChange(option: SelectOption) {
    this.groupForm.patchValue({ groupType: option.value });
    if (option.value === 'AD') {
      this.groupForm.patchValue({ entraGroupId: '' });
    }
  }
}
