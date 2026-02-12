import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { TextArea } from 'app/components/textarea/textarea';
import { DueDiligenceServicesService } from '../services/due-diligence-services.service';
import {
  DueDiligenceServiceOptionSubmission,
  DueDiligenceServiceOptionViewModel,
  DueDiligenceServiceOutputOptionSubmission,
  DueDiligenceServiceOutputOptionViewModel,
  DueDiligenceServiceOutputSubmission,
  DueDiligenceServiceOutputViewModel,
  DueDiligenceServiceSubmission,
  DueDiligenceServiceViewModel,
} from '../viewmodels/due-diligence-service';

@Component({
  selector: 'app-due-diligence-service-form',
  imports: [Button, Checkbox, DropDown, Icon, InputText, ReactiveFormsModule, TextArea],
  template: `
    <form class="flex flex-col gap-8" [formGroup]="form" (ngSubmit)="submit()">
      <!-- General Information -->
      <section class="flex flex-col gap-4">
        <div class="flex items-center gap-2 border-b border-base-300 pb-2">
          <app-icon iconCode="info" class="text-primary" />
          <h3 class="text-base font-semibold">General Information</h3>
        </div>

        <div class="grid grid-cols-1 gap-4 md:grid-cols-2">
          <app-input-text label="Code" [formControl]="form.controls.code" placeholder="e.g. ENV" />

          <app-input-text
            label="Name"
            [formControl]="form.controls.name"
            placeholder="e.g. Environmental" />

          <div class="md:col-span-2">
            <app-input-text
              label="Base URL"
              [formControl]="form.controls.baseUrl"
              placeholder="e.g. https://api.example.com" />
          </div>

          <div class="md:col-span-2">
            <app-textarea
              label="Description"
              [formControl]="form.controls.description"
              placeholder="Describe the service"
              rows="3" />
          </div>

          <div class="md:col-span-2">
            <app-checkbox label="Active" [formControl]="form.controls.isActive" />
          </div>
        </div>
      </section>

      <!-- Service Options -->
      <section class="flex flex-col gap-4">
        <div class="flex items-center justify-between border-b border-base-300 pb-2">
          <div class="flex items-center gap-2">
            <app-icon iconCode="settings" class="text-primary" />
            <h3 class="text-base font-semibold">Service Options</h3>
          </div>
          <app-button
            text="Add Option"
            icon="add"
            color="Ghost"
            size="Small"
            (click)="addOption()" />
        </div>

        <div class="flex flex-col gap-3">
          @for (opt of form.controls.options.controls; track $index) {
            <div class="flex flex-col gap-3 rounded-lg border border-base-300 bg-base-200/50 p-4">
              <div class="grid grid-cols-1 gap-4 md:grid-cols-4">
                <app-input-text label="Code" [formControl]="opt.controls.code" placeholder="Code" />
                <app-input-text label="Name" [formControl]="opt.controls.name" placeholder="Name" />
                <div class="flex flex-col gap-1">
                  <label
                    class="text-xs font-semibold text-base-content/60 uppercase"
                    for="opt-type-{{ $index }}"
                    >Type</label
                  >
                  <app-dropdown
                    id="opt-type-{{ $index }}"
                    [items]="typeOptions"
                    [formControl]="opt.controls.typeCode"
                    placeholder="Select Type">
                    <ng-template #selected let-item>{{ item }}</ng-template>
                    <ng-template #item let-item>{{ item }}</ng-template>
                  </app-dropdown>
                </div>

                @if (opt.controls.typeCode.value === 'Boolean') {
                  <div class="flex flex-col gap-1">
                    <label
                      class="text-xs font-semibold text-base-content/60 uppercase"
                      for="opt-default-{{ $index }}"
                      >Default</label
                    >
                    <app-dropdown
                      id="opt-default-{{ $index }}"
                      [items]="['true', 'false']"
                      [formControl]="opt.controls.defaultValue"
                      placeholder="Select Default">
                      <ng-template #selected let-item>{{ item }}</ng-template>
                      <ng-template #item let-item>{{ item }}</ng-template>
                    </app-dropdown>
                  </div>
                } @else {
                  <app-input-text
                    label="Default"
                    [formControl]="opt.controls.defaultValue"
                    placeholder="Default" />
                }
              </div>

              @if (
                opt.controls.typeCode.value === 'Dropdown' ||
                opt.controls.typeCode.value === 'Multi-Select Dropdown'
              ) {
                <div class="mt-2">
                  <app-textarea
                    label="Metadata (JSON)"
                    [formControl]="opt.controls.metadata"
                    placeholder='["Option 1", "Option 2"]'
                    rows="3" />
                </div>
              }

              <div class="mt-4 flex items-center justify-end border-t border-base-300 pt-2">
                <app-button
                  text="Remove Option"
                  icon="delete"
                  color="Ghost"
                  size="Small"
                  class="text-error"
                  (click)="removeOption($index)" />
              </div>
            </div>
          } @empty {
            <div
              class="flex flex-col items-center justify-center rounded-lg border-2 border-dashed border-base-300 py-8 opacity-50">
              <app-icon iconCode="settings" class="text-4xl" />
              <p class="mt-2 text-sm">No service options added yet</p>
            </div>
          }
        </div>
      </section>

      <!-- Outputs -->
      <section class="flex flex-col gap-4">
        <div class="flex items-center justify-between border-b border-base-300 pb-2">
          <div class="flex items-center gap-2">
            <app-icon iconCode="output" class="text-primary" />
            <h3 class="text-base font-semibold">Service Outputs</h3>
          </div>
          <app-button
            text="Add Output"
            icon="add"
            color="Ghost"
            size="Small"
            (click)="addOutput()" />
        </div>

        <div class="flex flex-col gap-3">
          @for (out of form.controls.outputs.controls; track $index) {
            <div class="flex flex-col gap-3 rounded-lg border border-base-300 bg-base-200/50 p-4">
              <div class="grid grid-cols-1 gap-4 md:grid-cols-2">
                <app-input-text label="Code" [formControl]="out.controls.code" placeholder="Code" />
                <app-input-text label="Name" [formControl]="out.controls.name" placeholder="Name" />
              </div>

              <!-- Nested Output Options -->
              <div class="mt-4 flex flex-col gap-4 border-l-2 border-primary/20 pl-6">
                <div class="flex items-center justify-between border-b border-base-300 pb-2">
                  <div class="flex items-center gap-2">
                    <app-icon iconCode="settings_input_component" class="text-sm text-primary" />
                    <h4 class="text-sm font-semibold">Options</h4>
                  </div>
                  <app-button
                    text="Add Option"
                    icon="add"
                    color="Ghost"
                    size="Small"
                    (click)="addOutputOption($index)" />
                </div>

                <div class="flex flex-col gap-3">
                  @for (
                    opt of out.controls.options.controls;
                    track $optIndex;
                    let $optIndex = $index
                  ) {
                    <div
                      class="flex flex-col gap-3 rounded-lg border border-base-300 bg-base-100 p-3">
                      <div class="grid grid-cols-1 gap-4 md:grid-cols-4">
                        <app-input-text
                          label="Code"
                          [formControl]="opt.controls.code"
                          placeholder="Code" />
                        <app-input-text
                          label="Name"
                          [formControl]="opt.controls.name"
                          placeholder="Name" />

                        <div class="flex flex-col gap-1">
                          <label
                            class="text-xs font-semibold text-base-content/60 uppercase"
                            for="out-{{ $index }}-opt-type-{{ $optIndex }}"
                            >Type</label
                          >
                          <app-dropdown
                            id="out-{{ $index }}-opt-type-{{ $optIndex }}"
                            [items]="typeOptions"
                            [formControl]="opt.controls.typeCode"
                            placeholder="Select Type">
                            <ng-template #selected let-item>{{ item }}</ng-template>
                            <ng-template #item let-item>{{ item }}</ng-template>
                          </app-dropdown>
                        </div>

                        @if (opt.controls.typeCode.value === 'Boolean') {
                          <div class="flex flex-col gap-1">
                            <label
                              class="text-xs font-semibold text-base-content/60 uppercase"
                              for="out-{{ $index }}-opt-default-{{ $optIndex }}"
                              >Default</label
                            >
                            <app-dropdown
                              id="out-{{ $index }}-opt-default-{{ $optIndex }}"
                              [items]="['true', 'false']"
                              [formControl]="opt.controls.defaultValue"
                              placeholder="Select Default">
                              <ng-template #selected let-item>{{ item }}</ng-template>
                              <ng-template #item let-item>{{ item }}</ng-template>
                            </app-dropdown>
                          </div>
                        } @else {
                          <app-input-text
                            label="Default"
                            [formControl]="opt.controls.defaultValue"
                            placeholder="Default" />
                        }
                      </div>

                      @if (
                        opt.controls.typeCode.value === 'Dropdown' ||
                        opt.controls.typeCode.value === 'Multi-Select Dropdown'
                      ) {
                        <div class="mt-2">
                          <app-textarea
                            label="Metadata (JSON)"
                            [formControl]="opt.controls.metadata"
                            placeholder='["Option 1", "Option 2"]'
                            rows="3" />
                        </div>
                      }

                      <div class="flex items-center justify-between border-t border-base-300 pt-2">
                        <app-checkbox label="Active" [formControl]="opt.controls.isActive" />
                        <app-button
                          text="Remove"
                          icon="delete"
                          color="Ghost"
                          size="Small"
                          class="text-error"
                          (click)="removeOutputOption($index, $optIndex)" />
                      </div>
                    </div>
                  }
                </div>
              </div>

              <div class="mt-4 flex items-center justify-between border-t border-base-300 pt-2">
                <app-checkbox label="Active" [formControl]="out.controls.isActive" />
                <app-button
                  text="Remove Output"
                  icon="delete"
                  color="Ghost"
                  size="Small"
                  class="text-error"
                  (click)="removeOutput($index)" />
              </div>
            </div>
          } @empty {
            <div
              class="flex flex-col items-center justify-center rounded-lg border-2 border-dashed border-base-300 py-8 opacity-50">
              <app-icon iconCode="list" class="text-4xl" />
              <p class="mt-2 text-sm">No outputs added yet</p>
            </div>
          }
        </div>
      </section>

      <div class="flex justify-end gap-2 border-t border-base-300 pt-6">
        <app-button
          type="button"
          text="Cancel"
          color="Ghost"
          size="Small"
          (click)="formCancel.emit()" />

        <app-button
          type="submit"
          [icon]="service() ? 'save' : 'add'"
          [text]="service() ? 'Save Changes' : 'Create Service'"
          color="Primary"
          size="Small"
          [disabled]="form.invalid || isSubmitting()"
          [loading]="isSubmitting()" />
      </div>

      @if (errorMessage()) {
        <div class="text-center text-sm text-error">{{ errorMessage() }}</div>
      }
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceServiceForm {
  private readonly dueDiligenceServicesService = inject(DueDiligenceServicesService);

  /** Data for the service being edited. If null, create mode. */
  readonly service = input<DueDiligenceServiceViewModel | null>(null);

  /** Emitted when the user cancels creation */
  readonly formCancel = output();
  /** Emitted when a service is successfully created */
  readonly created = output<DueDiligenceServiceViewModel>();
  /** Emitted when a service is successfully updated */
  readonly updated = output<DueDiligenceServiceViewModel>();

  protected readonly typeOptions = [
    'Number',
    'String',
    'Boolean',
    'Dropdown',
    'Multi-Select Dropdown',
  ];

  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly form = new FormGroup({
    code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    baseUrl: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    isActive: new FormControl(true, { nonNullable: true }),
    options: new FormArray<
      FormGroup<{
        typeCode: FormControl<string>;
        code: FormControl<string>;
        name: FormControl<string>;
        defaultValue: FormControl<string>;
        metadata: FormControl<string>;
      }>
    >([]),
    outputs: new FormArray<
      FormGroup<{
        code: FormControl<string>;
        name: FormControl<string>;
        isActive: FormControl<boolean>;
        options: FormArray<
          FormGroup<{
            typeCode: FormControl<string>;
            code: FormControl<string>;
            name: FormControl<string>;
            defaultValue: FormControl<string>;
            metadata: FormControl<string>;
            isActive: FormControl<boolean>;
          }>
        >;
      }>
    >([]),
  });

  constructor() {
    effect(() => {
      const service = this.service();

      if (service) {
        this.form.patchValue({
          code: service.code,
          name: service.name,
          description: service.description,
          baseUrl: service.baseUrl,
          isActive: service.isActive,
        });

        this.form.controls.options.clear();
        service.options?.forEach((opt) => this.addOption(opt));

        this.form.controls.outputs.clear();
        service.outputs.forEach((out) => this.addOutput(out));
      } else {
        this.form.reset({
          code: '',
          name: '',
          description: '',
          baseUrl: '',
          isActive: true,
        });
        this.form.controls.options.clear();
        this.form.controls.outputs.clear();
      }
    });
  }

  protected addOption(
    data?: DueDiligenceServiceOptionViewModel | DueDiligenceServiceOptionSubmission,
  ) {
    this.form.controls.options.push(
      new FormGroup({
        typeCode: new FormControl(data?.typeCode ?? '', {
          nonNullable: true,
          validators: [Validators.required],
        }),
        code: new FormControl(data?.code ?? '', {
          nonNullable: true,
          validators: [Validators.required],
        }),
        name: new FormControl(data?.name ?? '', {
          nonNullable: true,
          validators: [Validators.required],
        }),
        defaultValue: new FormControl(data?.defaultValue ?? '', { nonNullable: true }),
        metadata: new FormControl(data?.metadata ?? '', { nonNullable: true }),
      }),
    );
  }

  protected removeOption(index: number) {
    this.form.controls.options.removeAt(index);
  }

  protected addOutput(
    data?: DueDiligenceServiceOutputViewModel | DueDiligenceServiceOutputSubmission,
  ) {
    const group = new FormGroup({
      code: new FormControl(data?.code ?? '', {
        nonNullable: true,
        validators: [Validators.required],
      }),
      name: new FormControl(data?.name ?? '', {
        nonNullable: true,
        validators: [Validators.required],
      }),
      isActive: new FormControl(data?.isActive ?? true, { nonNullable: true }),
      options: new FormArray<
        FormGroup<{
          typeCode: FormControl<string>;
          code: FormControl<string>;
          name: FormControl<string>;
          defaultValue: FormControl<string>;
          metadata: FormControl<string>;
          isActive: FormControl<boolean>;
        }>
      >([]),
    });

    if ('options' in (data ?? {})) {
      (data as DueDiligenceServiceOutputViewModel).options.forEach(
        (opt: DueDiligenceServiceOutputOptionViewModel) => {
          group.controls.options.push(
            new FormGroup({
              typeCode: new FormControl(opt.typeCode ?? '', {
                nonNullable: true,
                validators: [Validators.required],
              }),
              code: new FormControl(opt.code ?? '', {
                nonNullable: true,
                validators: [Validators.required],
              }),
              name: new FormControl(opt.name ?? '', {
                nonNullable: true,
                validators: [Validators.required],
              }),
              defaultValue: new FormControl(opt.defaultValue ?? '', { nonNullable: true }),
              metadata: new FormControl(opt.metadata ?? '', { nonNullable: true }),
              isActive: new FormControl(opt.isActive ?? true, { nonNullable: true }),
            }),
          );
        },
      );
    }

    this.form.controls.outputs.push(group);
  }

  protected removeOutput(index: number) {
    this.form.controls.outputs.removeAt(index);
  }

  protected addOutputOption(outputIndex: number, data?: DueDiligenceServiceOutputOptionSubmission) {
    this.form.controls.outputs.at(outputIndex).controls.options.push(
      new FormGroup({
        typeCode: new FormControl(data?.typeCode ?? '', {
          nonNullable: true,
          validators: [Validators.required],
        }),
        code: new FormControl(data?.code ?? '', {
          nonNullable: true,
          validators: [Validators.required],
        }),
        name: new FormControl(data?.name ?? '', {
          nonNullable: true,
          validators: [Validators.required],
        }),
        defaultValue: new FormControl(data?.defaultValue ?? '', { nonNullable: true }),
        metadata: new FormControl(data?.metadata ?? '', { nonNullable: true }),
        isActive: new FormControl(data?.isActive ?? true, { nonNullable: true }),
      }),
    );
  }

  protected removeOutputOption(outputIndex: number, optionIndex: number) {
    this.form.controls.outputs.at(outputIndex).controls.options.removeAt(optionIndex);
  }

  protected submit() {
    if (this.form.invalid || this.isSubmitting()) {
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const submission: DueDiligenceServiceSubmission = {
      code: this.form.controls.code.value,
      name: this.form.controls.name.value,
      description: this.form.controls.description.value,
      baseUrl: this.form.controls.baseUrl.value,
      isActive: this.form.controls.isActive.value,
      options: this.form.controls.options.value as DueDiligenceServiceOptionSubmission[],
      outputs: this.form.controls.outputs.value as DueDiligenceServiceOutputSubmission[],
    };

    const service = this.service();

    if (service) {
      this.dueDiligenceServicesService.updateService(service.id, submission).subscribe({
        next: (updated) => {
          this.isSubmitting.set(false);
          this.updated.emit(updated);
        },
        error: (err) => {
          this.errorMessage.set(
            err?.status === 409
              ? 'A service with that code already exists.'
              : 'Failed to update service.',
          );
          this.isSubmitting.set(false);
        },
      });
    } else {
      this.dueDiligenceServicesService.createService(submission).subscribe({
        next: (created) => {
          this.form.reset({
            code: '',
            name: '',
            description: '',
            baseUrl: '',
            isActive: true,
          });
          this.form.controls.outputs.clear();
          this.isSubmitting.set(false);
          this.created.emit(created);
        },
        error: (err) => {
          this.errorMessage.set(
            err?.status === 409
              ? 'A service with that code already exists.'
              : 'Failed to create service.',
          );
          this.isSubmitting.set(false);
        },
      });
    }
  }
}
