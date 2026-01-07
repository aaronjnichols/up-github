import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DropDown } from 'app/components/dropdown/dropdown';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import {
  AvailableModule,
  ModuleSecurityGroupSubmission,
  ModuleSecurityGroupViewModel,
} from '../../services/module-security.service';

type SelectOption = {
  value: string;
  label: string;
};

@Component({
  selector: 'app-module-security-modal',
  imports: [Button, Checkbox, DropDown, InputText, Modal, ReactiveFormsModule],
  template: `
    <app-modal
      [(visible)]="visible"
      [title]="group() ? 'Edit Security Group' : 'Add Security Group'"
      (closed)="onClose()">
      <form [formGroup]="groupForm" (ngSubmit)="onSubmit()" class="flex flex-col gap-4">
        <div>
          <label class="label" for="group-module-dropdown">Module</label>
          <app-dropdown
            id="group-module-dropdown"
            [items]="moduleOptions()"
            [itemSize]="40"
            [selectedItem]="selectedGroupModule()"
            (selectionChange)="onGroupModuleChange($event)"
            placeholder="Select a module">
            <ng-template #selected let-item>
              {{ item.label }}
            </ng-template>
            <ng-template #item let-item>
              <div class="px-4 py-2">{{ item.label }}</div>
            </ng-template>
          </app-dropdown>
        </div>

        <div>
          <label class="label" for="role-type-dropdown">Role Type</label>
          <app-dropdown
            id="role-type-dropdown"
            [items]="roleTypeOptions()"
            [itemSize]="40"
            [selectedItem]="selectedRoleType()"
            (selectionChange)="onRoleTypeChange($event)"
            placeholder="Select a role type">
            <ng-template #selected let-item>
              {{ item.label }}
            </ng-template>
            <ng-template #item let-item>
              <div class="px-4 py-2">{{ item.label }}</div>
            </ng-template>
          </app-dropdown>
        </div>

        <div>
          <label class="label" for="group-type-dropdown">Group Type</label>
          <app-dropdown
            id="group-type-dropdown"
            [items]="groupTypeOptions()"
            [itemSize]="40"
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
          <app-input-text
            label="Security Group (AD Group Name)"
            formControlName="securityGroup"
            placeholder="e.g., Domain Users" />
        } @else {
          <app-input-text
            label="Security Group Name"
            formControlName="securityGroup"
            placeholder="e.g., Engineering - Dynamic Group" />
          <app-input-text
            label="Entra Group ID"
            formControlName="entraGroupId"
            placeholder="e.g., 00000000-0000-0000-0000-000000000000"
            required />
        }

        <app-input-text
          label="Description (Optional)"
          formControlName="description"
          placeholder="Brief description of this security group policy" />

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
export class ModuleSecurityModalComponent {
  private readonly fb = inject(FormBuilder);

  visible = model.required<boolean>();
  group = input<ModuleSecurityGroupViewModel | null>(null);
  availableModules = input.required<AvailableModule[]>();
  isSubmitting = input(false);
  preselectedModuleCode = input<string | null>(null);

  save = output<ModuleSecurityGroupSubmission>();

  readonly groupForm = this.fb.group({
    moduleCode: ['', Validators.required],
    roleType: ['', Validators.required],
    securityGroup: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', Validators.maxLength(500)],
    groupType: ['AD', Validators.required],
    entraGroupId: [''],
    isEnabled: [true],
  });

  protected readonly groupModuleCodeValue = toSignal(
    this.groupForm.controls.moduleCode.valueChanges,
    {
      initialValue: this.groupForm.controls.moduleCode.value,
    },
  );

  protected readonly groupRoleTypeValue = toSignal(this.groupForm.controls.roleType.valueChanges, {
    initialValue: this.groupForm.controls.roleType.value,
  });

  protected readonly groupTypeValue = toSignal(this.groupForm.controls.groupType.valueChanges, {
    initialValue: this.groupForm.controls.groupType.value,
  });

  protected readonly groupTypeOptions = signal<SelectOption[]>([
    { value: 'AD', label: 'Active Directory' },
    { value: 'EntraDynamic', label: 'Entra Dynamic Group' },
  ]);

  protected readonly moduleOptions = computed<SelectOption[]>(() =>
    this.availableModules().map((m) => ({
      value: m.moduleCode,
      label: m.name,
    })),
  );

  protected readonly roleTypeOptions = signal<SelectOption[]>([
    { value: 'User', label: 'User' },
    { value: 'Admin', label: 'Admin' },
  ]);

  protected readonly selectedGroupModule = computed(() => {
    const code = this.groupModuleCodeValue();
    return this.moduleOptions().find((o) => o.value === code) ?? null;
  });

  protected readonly selectedRoleType = computed(() => {
    const type = this.groupRoleTypeValue();
    return this.roleTypeOptions().find((o) => o.value === type) ?? null;
  });

  protected readonly selectedGroupType = computed(() => {
    const type = this.groupTypeValue();
    return this.groupTypeOptions().find((o) => o.value === type) ?? null;
  });

  constructor() {
    effect(() => {
      // Need to handle both editing an existing group AND opening with a preselected module
      const g = this.group();
      const code = this.preselectedModuleCode();

      if (g) {
        this.groupForm.patchValue({
          moduleCode: g.moduleCode,
          roleType: g.roleType,
          securityGroup: g.securityGroup,
          description: g.description,
          groupType: g.groupType,
          entraGroupId: g.entraGroupId ?? '',
          isEnabled: g.isEnabled,
        });
        this.updateRoleTypes(g.moduleCode);
      } else {
        this.groupForm.reset({
          moduleCode: code ?? '',
          roleType: '',
          securityGroup: '',
          description: '',
          groupType: 'AD',
          entraGroupId: '',
          isEnabled: true,
        });
        if (code) {
          this.updateRoleTypes(code);
          // Auto-select if only one
          const mod = this.availableModules().find((m) => m.moduleCode === code);
          if (mod && mod.roleTypes.length === 1) {
            this.groupForm.patchValue({ roleType: mod.roleTypes[0] });
          }
        }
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
      const submission: ModuleSecurityGroupSubmission = {
        moduleCode: val.moduleCode!,
        roleType: val.roleType!,
        securityGroup: val.securityGroup!,
        description: val.description ?? null,
        groupType,
        entraGroupId: val.entraGroupId && groupType === 'EntraDynamic' ? val.entraGroupId : null,
        isEnabled: val.isEnabled!,
      };
      this.save.emit(submission);
    }
  }

  onGroupModuleChange(option: SelectOption) {
    this.groupForm.patchValue({ moduleCode: option.value });
    this.updateRoleTypes(option.value);
  }

  onRoleTypeChange(option: SelectOption) {
    this.groupForm.patchValue({ roleType: option.value });
  }

  onGroupTypeChange(option: SelectOption) {
    this.groupForm.patchValue({ groupType: option.value });
    if (option.value === 'AD') {
      this.groupForm.patchValue({ entraGroupId: '' });
    }
  }

  private updateRoleTypes(moduleCode: string) {
    const module = this.availableModules().find((m) => m.moduleCode === moduleCode);
    if (module) {
      const roleTypes = module.roleTypes.map((rt) => ({ value: rt, label: rt }));
      this.roleTypeOptions.set(roleTypes);
      if (roleTypes.length === 1 && !this.groupForm.controls.roleType.value) {
        this.groupForm.patchValue({ roleType: roleTypes[0].value });
      }
    }
  }
}
