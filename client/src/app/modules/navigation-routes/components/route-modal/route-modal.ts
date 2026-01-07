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
import { Icon, IconCode } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import {
  AvailableModule,
  ModuleSecurityGroupViewModel,
} from '../../services/module-security.service';
import { NavigationRouteManagementViewModel, NavigationRouteSubmission } from '../../viewmodels';

type SelectOption = {
  value: string;
  label: string;
};

@Component({
  selector: 'app-navigation-route-modal',
  imports: [Button, Checkbox, DropDown, Icon, InputText, Modal, ReactiveFormsModule],
  template: `
    <app-modal
      [(visible)]="visible"
      [title]="route() ? 'Edit Navigation Route' : 'Add New Navigation Route'"
      (closed)="onClose()">
      <form [formGroup]="routeForm" (ngSubmit)="onSubmit()" class="flex flex-col gap-4">
        <div class="grid grid-cols-1 gap-4 md:grid-cols-2">
          <app-input-text
            label="Name"
            formControlName="name"
            placeholder="Enter route name"
            class="md:col-span-2" />

          <app-input-text
            label="Description"
            formControlName="description"
            placeholder="Enter description (optional)"
            class="md:col-span-2" />

          <app-input-text
            label="Route Code"
            formControlName="routeCode"
            placeholder="e.g., roles, projects" />

          <div class="relative">
            <app-input-text
              label="Icon Code"
              formControlName="iconCode"
              placeholder="e.g., dashboard, settings" />
            @if (iconCodeValue()) {
              <div class="absolute top-[3.25rem] right-3 -translate-y-1/2">
                <app-icon [iconCode]="getIconCode(iconCodeValue()!)" class="text-primary" />
              </div>
            }
          </div>

          <app-input-text
            label="External URI"
            formControlName="externalURI"
            placeholder="https://example.com (optional)"
            class="md:col-span-2" />

          <div class="md:col-span-2">
            <label class="label" for="route-module-dropdown">Linked Module</label>
            <app-dropdown
              id="route-module-dropdown"
              [items]="moduleOptions()"
              [selectedItem]="selectedRouteModule()"
              (selectionChange)="onRouteModuleChange($event)"
              [itemSize]="40"
              placeholder="Select a module to inherit security">
              <ng-template #selected let-item>
                {{ item.label }}
              </ng-template>
              <ng-template #item let-item>
                <div class="px-4 py-2">{{ item.label }}</div>
              </ng-template>
            </app-dropdown>
            @if (!routeModuleCodeValue()) {
              <p class="mt-1 text-xs opacity-50">
                Link to a module to inherit its security configuration.
              </p>
            }
          </div>

          @if (routeModuleCodeValue()) {
            <div class="mt-4 md:col-span-2">
              <div class="mb-3 flex items-center justify-between">
                <h4 class="text-xs font-bold tracking-widest uppercase opacity-40">
                  Module Security Groups
                </h4>
                <app-button
                  size="ExtraSmall"
                  text="Add Group"
                  icon="add"
                  variant="ghost"
                  (click)="addGroup.emit(routeModuleCodeValue()!)" />
              </div>

              <div class="max-h-48 space-y-2 overflow-y-auto pr-2">
                @for (group of moduleRelatedGroups(); track group.id) {
                  <div
                    class="group/item flex items-center justify-between rounded-xl border border-base-300 bg-base-200/50 p-3">
                    <div class="flex flex-col">
                      <div class="flex items-center gap-2">
                        <span
                          class="badge badge-sm font-bold"
                          [class.badge-primary]="group.roleType === 'Admin'"
                          [class.badge-secondary]="group.roleType === 'User'">
                          {{ group.roleType }}
                        </span>
                        <span class="font-mono text-xs">{{ group.securityGroup }}</span>
                      </div>
                      @if (group.description) {
                        <span class="mt-1 text-[10px] opacity-50">{{ group.description }}</span>
                      }
                    </div>
                    <div class="flex gap-1">
                      <button
                        type="button"
                        class="btn btn-circle btn-ghost btn-xs"
                        (click)="editGroup.emit(group)">
                        <app-icon iconCode="edit" />
                      </button>
                      <button
                        type="button"
                        class="btn btn-circle text-error btn-ghost btn-xs"
                        (click)="deleteGroup.emit(group)">
                        <app-icon iconCode="delete" />
                      </button>
                    </div>
                  </div>
                } @empty {
                  <div
                    class="rounded-xl border-2 border-dashed border-base-300 py-6 text-center opacity-30">
                    <p class="text-[10px] font-bold uppercase">
                      No groups configured for this module
                    </p>
                  </div>
                }
              </div>
            </div>
          }

          @if (!routeModuleCodeValue()) {
            <app-input-text
              label="Security Group(s) (separated by | character)"
              formControlName="securityGroups"
              placeholder="e.g., Domain Users"
              class="md:col-span-2" />

            <app-input-text
              label="Entra Group ID(s) (separated by | character)"
              formControlName="entraGroupIds"
              placeholder="e.g., 00000000-0000-0000-0000-000000000000"
              class="md:col-span-2" />

            <p class="text-xs opacity-50 md:col-span-2">
              Use the <code class="rounded bg-base-300 px-1">|</code> character to specify multiple
              AD groups or Entra Group IDs. Users will have access if they belong to
              <strong>any</strong> of the specified groups.
            </p>
          }
        </div>

        <div class="flex flex-wrap gap-4">
          <app-checkbox
            label="Open in New Tab"
            [checked]="routeForm.get('openInNewTab')?.value ?? false"
            (checkedChange)="routeForm.patchValue({ openInNewTab: $event })" />

          <app-checkbox
            label="Enabled"
            [checked]="routeForm.get('isEnabled')?.value ?? false"
            (checkedChange)="routeForm.patchValue({ isEnabled: $event })" />

          <app-checkbox
            label="Beta"
            [checked]="routeForm.get('isBeta')?.value ?? false"
            (checkedChange)="routeForm.patchValue({ isBeta: $event })" />
        </div>

        <div class="mt-4 flex justify-end gap-2">
          <app-button text="Cancel" color="Ghost" (click)="onClose()" />
          <app-button
            type="submit"
            [text]="route() ? 'Update Route' : 'Create Route'"
            color="Primary"
            [loading]="isSubmitting()"
            [disabled]="routeForm.invalid || isSubmitting()" />
        </div>
      </form>
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NavigationRouteModalComponent {
  private readonly fb = inject(FormBuilder);

  visible = model.required<boolean>();
  route = input<NavigationRouteManagementViewModel | null>(null);
  availableModules = input.required<AvailableModule[]>();
  securityGroups = input.required<ModuleSecurityGroupViewModel[]>();
  isSubmitting = input(false);

  save = output<NavigationRouteSubmission>();
  addGroup = output<string>(); // Emits module code
  editGroup = output<ModuleSecurityGroupViewModel>();
  deleteGroup = output<ModuleSecurityGroupViewModel>();

  readonly routeForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(500)]],
    routeCode: ['', [Validators.required, Validators.maxLength(100)]],
    iconCode: ['', [Validators.maxLength(50)]],
    externalURI: ['', [Validators.maxLength(200)]],
    moduleCode: [''],
    securityGroups: ['', [Validators.maxLength(500)]],
    entraGroupIds: ['', [Validators.maxLength(1000)]],
    openInNewTab: [false],
    isEnabled: [true],
    isBeta: [false],
  });

  protected readonly routeModuleCodeValue = toSignal(
    this.routeForm.controls.moduleCode.valueChanges,
    {
      initialValue: this.routeForm.controls.moduleCode.value,
    },
  );

  protected readonly iconCodeValue = toSignal(this.routeForm.controls.iconCode.valueChanges, {
    initialValue: this.routeForm.controls.iconCode.value,
  });

  protected readonly moduleOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'None' },
    ...this.availableModules().map((m) => ({
      value: m.moduleCode,
      label: m.name,
    })),
  ]);

  protected readonly selectedRouteModule = computed(() => {
    const code = this.routeModuleCodeValue();
    return this.moduleOptions().find((o) => o.value === code) ?? null;
  });

  protected readonly moduleRelatedGroups = computed(() => {
    const code = this.routeModuleCodeValue();
    if (!code) return [];
    return this.securityGroups().filter((g) => g.moduleCode === code);
  });

  constructor() {
    effect(() => {
      const r = this.route();
      if (r) {
        this.routeForm.patchValue({
          name: r.name,
          description: r.description,
          routeCode: r.routeCode,
          iconCode: r.iconCode,
          externalURI: r.externalURI,
          moduleCode: r.moduleCode ?? '',
          securityGroups: r.securityGroups,
          entraGroupIds: r.entraGroupIds ?? '',
          openInNewTab: r.openInNewTab,
          isEnabled: r.isEnabled,
          isBeta: r.isBeta,
        });
      } else {
        this.routeForm.reset({
          name: '',
          description: '',
          routeCode: '',
          iconCode: '',
          externalURI: '',
          moduleCode: '',
          securityGroups: '',
          entraGroupIds: '',
          openInNewTab: false,
          isEnabled: true,
          isBeta: false,
        });
      }
    });
  }

  onClose() {
    this.visible.set(false);
  }

  onSubmit() {
    if (this.routeForm.valid) {
      const val = this.routeForm.value;
      const submission: NavigationRouteSubmission = {
        name: val.name!,
        description: val.description!,
        routeCode: val.routeCode!,
        iconCode: val.iconCode!,
        externalURI: val.externalURI!,
        moduleCode: val.moduleCode || null,
        securityGroups: val.securityGroups!,
        entraGroupIds: val.entraGroupIds || null,
        openInNewTab: val.openInNewTab!,
        isEnabled: val.isEnabled!,
        isBeta: val.isBeta!,
      };
      this.save.emit(submission);
    }
  }

  onRouteModuleChange(option: SelectOption) {
    this.routeForm.patchValue({ moduleCode: option.value });
  }

  getIconCode(iconCode: string): IconCode {
    return iconCode as IconCode;
  }
}
