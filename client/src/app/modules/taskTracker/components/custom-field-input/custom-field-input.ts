import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';
import { ElementIdService } from 'app/services/element-id-service';
import { CustomFieldDefinition, TaskCustomFieldValue } from '../../viewmodels/custom-field';

@Component({
  selector: 'app-custom-field-input',
  imports: [CommonModule, Icon],
  template: `
    <div class="form-control">
      <label
        class="label-text mb-2 flex items-center gap-2 text-xs font-bold text-base-content/40 uppercase"
        [for]="inputId()"
        [title]="field().description">
        <app-icon [iconCode]="getFieldIcon(field().fieldType)" class="text-sm" />
        {{ field().label }}
        @if (field().isRequired) {
          <span class="text-error">*</span>
        }
      </label>

      @switch (field().fieldType) {
        @case ('Boolean') {
          <input
            [id]="inputId()"
            type="checkbox"
            class="checkbox checkbox-primary"
            [checked]="value()?.booleanValue ?? false"
            (change)="onBooleanChange($event)" />
        }
        @case ('Text') {
          <input
            [id]="inputId()"
            type="text"
            class="input-bordered input w-full"
            [value]="value()?.textValue ?? ''"
            (input)="onTextChange($event)"
            [class.input-error]="hasError()" />
        }
        @case ('Number') {
          <input
            [id]="inputId()"
            type="number"
            step="any"
            class="input-bordered input w-full"
            [value]="value()?.numberValue ?? ''"
            (input)="onNumberChange($event)"
            [class.input-error]="hasError()" />
        }
        @case ('Dropdown') {
          <select
            [id]="inputId()"
            class="select-bordered select w-full"
            [value]="value()?.optionId ?? ''"
            (change)="onDropdownChange($event)"
            [class.select-error]="hasError()">
            <option value="">Select...</option>
            @for (option of field().options; track option.id) {
              <option [value]="option.id">{{ option.value }}</option>
            }
            @if (isAdmin()) {
              <option value="__add_new__">+ Add new option...</option>
            }
          </select>
        }
      }

      @if (hasError()) {
        <span class="label">
          <span class="label-text-alt text-error">This field is required</span>
        </span>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomFieldInput {
  private readonly elementIdService = inject(ElementIdService);

  readonly field = input.required<CustomFieldDefinition>();
  readonly value = input<TaskCustomFieldValue | null>(null);
  readonly isAdmin = input<boolean>(false);
  readonly touched = input<boolean>(false);

  readonly valueChange = output<TaskCustomFieldValue>();
  readonly addOption = output<string>();

  protected readonly inputId = computed(() => `field-${this.field().id}`);

  protected hasError = computed(() => {
    return this.field().isRequired && this.touched() && !this.hasValue();
  });

  private hasValue(): boolean {
    const v = this.value();
    if (!v) return false;
    switch (this.field().fieldType) {
      case 'Boolean':
        return true; // Booleans always have a value (false is valid)
      case 'Text':
        return !!v.textValue?.trim();
      case 'Number':
        return v.numberValue !== undefined && v.numberValue !== null;
      case 'Dropdown':
        return !!v.optionId;
      default:
        return false;
    }
  }

  protected getFieldIcon(type: string): IconCode {
    switch (type) {
      case 'Boolean':
        return 'check_box' as IconCode;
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

  protected onBooleanChange(event: Event) {
    const checked = (event.target as HTMLInputElement).checked;
    this.valueChange.emit({
      customFieldDefinitionId: this.field().id,
      booleanValue: checked,
    });
  }

  protected onTextChange(event: Event) {
    const val = (event.target as HTMLInputElement).value;
    this.valueChange.emit({
      customFieldDefinitionId: this.field().id,
      textValue: val,
    });
  }

  protected onNumberChange(event: Event) {
    const val = (event.target as HTMLInputElement).value;
    this.valueChange.emit({
      customFieldDefinitionId: this.field().id,
      numberValue: val ? parseFloat(val) : undefined,
    });
  }

  protected onDropdownChange(event: Event) {
    const val = (event.target as HTMLSelectElement).value;
    if (val === '__add_new__') {
      const newValue = prompt('Enter new option value:');
      if (newValue?.trim()) {
        this.addOption.emit(newValue.trim());
      }
      (event.target as HTMLSelectElement).value = this.value()?.optionId?.toString() ?? '';
      return;
    }

    this.valueChange.emit({
      customFieldDefinitionId: this.field().id,
      optionId: val ? parseInt(val) : undefined,
    });
  }
}
