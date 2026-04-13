import { CdkDragDrop, DragDropModule, moveItemInArray } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Icon, IconCode } from 'app/components/icon/icon';
import { ElementIdService } from 'app/services/element-id-service';
import {
  CreateCustomFieldRequest,
  CustomFieldDefinition,
  CustomFieldType,
  UpdateCustomFieldRequest,
} from '../../viewmodels/custom-field';

@Component({
  selector: 'app-custom-field-manager',
  imports: [CommonModule, DragDropModule, Icon, ReactiveFormsModule],
  template: `
    <div class="space-y-6">
      <div class="rounded-lg border border-base-300 bg-base-200/30 p-4">
        <h3 class="mb-4 text-sm font-bold tracking-wider text-base-content/50 uppercase">
          {{ editingFieldId() ? 'Edit Custom Field' : 'Create New Custom Field' }}
        </h3>

        <form [formGroup]="fieldForm" (ngSubmit)="onSubmit()" class="space-y-4">
          <div class="grid grid-cols-1 gap-4 md:grid-cols-2">
            <div class="form-control">
              <label class="label" [for]="labelId">
                <span class="label-text font-semibold">Label</span>
              </label>
              <input
                [id]="labelId"
                type="text"
                formControlName="label"
                placeholder="e.g., Department, Priority Code..."
                class="input-bordered input w-full"
                [class.input-error]="
                  fieldForm.get('label')?.invalid && fieldForm.get('label')?.touched
                " />
            </div>

            <div class="form-control">
              <label class="label" [for]="typeId">
                <span class="label-text font-semibold">Field Type</span>
              </label>
              <select
                [id]="typeId"
                formControlName="fieldType"
                class="select-bordered select w-full"
                [attr.disabled]="editingFieldId() ? true : null">
                <option value="Text">Text</option>
                <option value="Number">Number</option>
                <option value="Boolean">Boolean</option>
                <option value="Date">Date</option>
                <option value="Employee">Employee</option>
                <option value="Dropdown">Dropdown</option>
              </select>
            </div>
          </div>

          <div class="form-control">
            <label class="label" [for]="descriptionId">
              <span class="label-text font-semibold">Description (Optional Tooltip)</span>
            </label>
            <textarea
              [id]="descriptionId"
              formControlName="description"
              placeholder="Explain how to use this field..."
              class="textarea-bordered textarea h-20 w-full"></textarea>
          </div>

          <div class="form-control">
            <label class="label cursor-pointer items-start justify-start gap-3">
              <input
                type="checkbox"
                formControlName="isRequired"
                class="checkbox mt-0.5 checkbox-primary" />
              <span class="label-text whitespace-normal"
                >Mark as required (tasks cannot be saved without a value)</span
              >
            </label>
          </div>

          @if (fieldForm.get('fieldType')?.value === 'Dropdown') {
            <div class="form-control">
              <div class="label">
                <span class="label-text font-semibold">Dropdown Options</span>
              </div>
              <div class="space-y-2">
                @for (option of displayOptions(); track $index) {
                  <div class="flex items-center gap-2">
                    <input
                      type="text"
                      [value]="option"
                      (change)="updateTempOption($index, $any($event.target).value)"
                      (keydown.enter)="$event.preventDefault()"
                      class="input-bordered input input-sm flex-1"
                      [readonly]="editingFieldId() !== null" />
                    <button
                      type="button"
                      (click)="removeTempOption($index)"
                      class="btn btn-square text-error btn-ghost btn-sm"
                      [disabled]="editingFieldId() !== null">
                      <app-icon iconCode="delete" class="text-xs" />
                    </button>
                  </div>
                }
                <form
                  (submit)="
                    $event.preventDefault(); $event.stopPropagation(); addTempOption(newOptionInput)
                  "
                  class="flex gap-2">
                  <input
                    #newOptionInput
                    type="text"
                    placeholder="New option..."
                    class="input-bordered input input-sm flex-1" />
                  <button type="submit" class="btn btn-square btn-sm btn-primary">
                    <app-icon iconCode="add" class="text-xs" />
                  </button>
                </form>
              </div>
            </div>
          }

          <div class="flex justify-end gap-2 pt-2">
            @if (editingFieldId()) {
              <button type="button" (click)="cancelEdit()" class="btn btn-ghost btn-sm">
                Cancel
              </button>
            }
            <button type="submit" class="btn btn-sm btn-primary" [disabled]="fieldForm.invalid">
              {{ editingFieldId() ? 'Update Field' : 'Create Field' }}
            </button>
          </div>
        </form>
      </div>

      <div class="space-y-3">
        <h3 class="text-sm font-bold tracking-wider text-base-content/50 uppercase">
          Configured Fields
        </h3>

        @if (fields().length === 0) {
          <div
            class="rounded-lg border border-dashed border-base-300 py-8 text-center text-base-content/40">
            No custom fields defined for this project.
          </div>
        } @else {
          <div
            class="space-y-2"
            cdkDropList
            [cdkDropListData]="orderedFields()"
            (cdkDropListDropped)="onDrop($event)">
            @for (field of orderedFields(); track field.id) {
              <div
                class="flex items-center justify-between rounded-lg border border-base-300 bg-base-100 p-3"
                cdkDrag>
                <div class="flex items-center gap-3">
                  <button
                    type="button"
                    class="btn btn-square cursor-move rounded-md bg-base-200 p-2 text-base-content/60 btn-ghost btn-sm"
                    cdkDragHandle
                    aria-label="Reorder custom field">
                    <app-icon iconCode="drag_indicator" class="text-xl" />
                  </button>
                  <div class="rounded-md bg-base-200 p-2 text-base-content/60">
                    <app-icon [iconCode]="getFieldIcon(field.fieldType)" class="text-xl" />
                  </div>
                  <div>
                    <div class="flex items-center gap-2">
                      <span class="font-bold">{{ field.label }}</span>
                      @if (field.isRequired) {
                        <span class="badge badge-xs badge-error">Required</span>
                      }
                    </div>
                    <div class="text-xs text-base-content/50">
                      {{ field.fieldType }}
                      @if (field.description) {
                        • {{ field.description }}
                      }
                    </div>
                  </div>
                </div>

                <div class="flex gap-1">
                  <button (click)="editField(field)" class="btn btn-square btn-ghost btn-sm">
                    <app-icon iconCode="edit" class="text-base" />
                  </button>
                  <button
                    (click)="fieldDeleted.emit(field.id)"
                    class="btn btn-square text-error btn-ghost btn-sm">
                    <app-icon iconCode="delete" class="text-base" />
                  </button>
                </div>
              </div>
            }
          </div>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomFieldManager {
  private readonly fb = inject(FormBuilder);
  private readonly elementIdService = inject(ElementIdService);

  /** List of custom field definitions */
  readonly fields = input<CustomFieldDefinition[]>([]);

  /** Optional project ID the fields belong to */
  readonly projectId = input<number | null>(null);

  /** Whether the current user has admin permissions */
  readonly isAdmin = input.required<boolean>();

  /** Emitted when a new custom field is created */
  readonly fieldCreated = output<CreateCustomFieldRequest>();

  /** Emitted when a custom field is updated */
  readonly fieldUpdated = output<{ id: number; field: UpdateCustomFieldRequest }>();

  /** Emitted when a custom field is deleted */
  readonly fieldDeleted = output<number>();

  /** Emitted when an option is added to a dropdown field */
  readonly optionAdded = output<{ fieldId: number; value: string }>();

  /** Emitted when an option is deleted from a dropdown field */
  readonly optionDeleted = output<number>();

  /** Emitted when custom fields are reordered */
  readonly fieldsReordered = output<number[]>();

  protected readonly labelId = this.elementIdService.generateId();
  protected readonly typeId = this.elementIdService.generateId();
  protected readonly descriptionId = this.elementIdService.generateId();

  protected readonly editingFieldId = signal<number | null>(null);
  protected readonly tempOptions = signal<string[]>([]);
  protected readonly orderedFields = signal<CustomFieldDefinition[]>([]);

  protected readonly displayOptions = computed(() => {
    const eid = this.editingFieldId();
    if (eid) {
      const field = this.fields().find((f) => f.id === eid);
      return field?.options.map((o) => o.value) ?? [];
    }
    return this.tempOptions();
  });

  protected readonly fieldForm = this.fb.nonNullable.group({
    label: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.maxLength(500)]],
    fieldType: ['Text' as CustomFieldType, [Validators.required]],
    isRequired: [false, [Validators.required]],
    displayOrder: [0, [Validators.required]],
  });

  constructor() {
    effect(() => {
      this.orderedFields.set([...this.fields()].sort((a, b) => a.displayOrder - b.displayOrder));
    });
  }

  protected getFieldIcon(type: CustomFieldType): IconCode {
    switch (type) {
      case 'Boolean':
        return 'check_box' as IconCode;
      case 'Date':
        return 'event' as IconCode;
      case 'Employee':
        return 'person_search' as IconCode;
      case 'Text':
        return 'short_text' as IconCode;
      case 'Number':
        return 'pin' as IconCode;
      case 'Dropdown':
        return 'arrow_drop_down_circle' as IconCode;
      default:
        return 'help' as IconCode;
    }
  }

  protected addTempOption(input: HTMLInputElement) {
    const val = input.value.trim();
    if (val) {
      if (this.editingFieldId()) {
        this.optionAdded.emit({ fieldId: this.editingFieldId()!, value: val });
        input.value = '';
      } else {
        this.tempOptions.update((opt) => [...opt, val]);
        input.value = '';
      }
    }
  }

  protected updateTempOption(index: number, val: string) {
    if (this.editingFieldId()) return; // Options edited individually via optionAdded/Deleted when editing
    this.tempOptions.update((opt) => {
      const copy = [...opt];
      copy[index] = val;
      return copy;
    });
  }

  protected removeTempOption(index: number) {
    // When editing, options have real IDs and should be deleted via optionDeleted output
    // This UI currently handles temp options for NEW fields.
    // For existing fields, it should probably show current options with delete buttons that emit optionDeleted.
    if (this.editingFieldId()) {
      const field = this.fields().find((f) => f.id === this.editingFieldId());
      if (field) {
        const option = field.options[index];
        if (option) {
          this.optionDeleted.emit(option.id);
        }
      }
      return;
    }
    this.tempOptions.update((opt) => opt.filter((_, i) => i !== index));
  }

  protected editField(field: CustomFieldDefinition) {
    this.editingFieldId.set(field.id);
    this.fieldForm.patchValue({
      label: field.label,
      description: field.description ?? '',
      fieldType: field.fieldType,
      isRequired: field.isRequired,
      displayOrder: field.displayOrder,
    });
  }

  protected cancelEdit() {
    this.editingFieldId.set(null);
    this.fieldForm.reset({
      label: '',
      description: '',
      fieldType: 'Text',
      isRequired: false,
      displayOrder: this.fields().length,
    });
    this.tempOptions.set([]);
  }

  protected onSubmit() {
    if (this.fieldForm.invalid) return;

    const formVal = this.fieldForm.getRawValue();

    if (this.editingFieldId()) {
      this.fieldUpdated.emit({
        id: this.editingFieldId()!,
        field: {
          label: formVal.label,
          description: formVal.description,
          isRequired: formVal.isRequired,
          displayOrder: formVal.displayOrder,
        },
      });
      this.cancelEdit();
    } else {
      this.fieldCreated.emit({
        projectId: this.projectId(),
        label: formVal.label,
        description: formVal.description,
        fieldType: formVal.fieldType,
        isRequired: formVal.isRequired,
        displayOrder: this.fields().length,
        options: formVal.fieldType === 'Dropdown' ? this.tempOptions() : [],
      });
      this.cancelEdit();
    }
  }

  protected onDrop(event: CdkDragDrop<CustomFieldDefinition[]>) {
    if (event.previousIndex === event.currentIndex) {
      return;
    }

    const next = [...this.orderedFields()];
    moveItemInArray(next, event.previousIndex, event.currentIndex);
    const reordered = next.map((field, index) => ({ ...field, displayOrder: index }));

    this.orderedFields.set(reordered);
    this.fieldsReordered.emit(reordered.map((field) => field.id));
  }
}
