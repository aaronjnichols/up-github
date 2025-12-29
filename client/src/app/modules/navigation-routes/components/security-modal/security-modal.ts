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

        <app-input-text
          label="Security Group (AD Group Name)"
          formControlName="securityGroup"
          placeholder="e.g., Domain Users" />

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
          isEnabled: g.isEnabled,
        });
        this.updateRoleTypes(g.moduleCode);
      } else {
        this.groupForm.reset({
          moduleCode: code ?? '',
          roleType: '',
          securityGroup: '',
          description: '',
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
      const submission: ModuleSecurityGroupSubmission = {
        moduleCode: val.moduleCode!,
        roleType: val.roleType!,
        securityGroup: val.securityGroup!,
        description: val.description ?? null,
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
