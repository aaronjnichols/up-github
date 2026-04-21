import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';
import { SingleUserPicker } from 'app/components/user/single-user-picker/single-user-picker';
import { ElementIdService } from 'app/services/element-id-service';
import { normalizeDateOnlyString } from '../../utils/date-utils';
import { CustomFieldDefinition, TaskCustomFieldValue } from '../../viewmodels/custom-field';

@Component({
  selector: 'app-custom-field-input',
  imports: [CommonModule, Icon, SingleUserPicker],
  template: `
    <div>
      <label class="sidebar-label" [for]="inputId()" [title]="field().description">
        <app-icon [iconCode]="getFieldIcon(field().fieldType)" class="text-[14px]" />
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
            class="input input-sm h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 text-[13px] font-semibold hover:border-base-300 focus:ring-0"
            [value]="value()?.textValue ?? ''"
            (input)="onTextChange($event)"
            [class.input-error]="hasError()" />
        }
        @case ('Number') {
          <input
            [id]="inputId()"
            type="number"
            step="any"
            class="input input-sm h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 text-[13px] font-semibold hover:border-base-300 focus:ring-0"
            [value]="value()?.numberValue ?? ''"
            (input)="onNumberChange($event)"
            [class.input-error]="hasError()" />
        }
        @case ('Date') {
          <input
            [id]="inputId()"
            type="date"
            class="input input-sm h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 text-[13px] font-semibold hover:border-base-300 focus:ring-0"
            [value]="value()?.dateValue ?? ''"
            (input)="onDateChange($event)"
            [class.input-error]="hasError()" />
        }
        @case ('Employee') {
          <app-single-user-picker
            [excludeEmails]="employeeExcludeEmails()"
            [placeholder]="'Search employee...'"
            [value]="value()?.employeeValue ?? null"
            (cleared)="clearEmployeeSelection()"
            (userSelected)="onEmployeeSelected($event)" />
        }
        @case ('Dropdown') {
          <select
            [id]="inputId()"
            class="select h-9 min-h-0 w-full rounded-lg border-base-200 bg-base-100 select-sm text-[13px] font-semibold hover:border-base-300 focus:ring-0"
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
  styles: [
    `
      .sidebar-label {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        font-size: 0.7rem;
        font-weight: 700;
        color: oklch(var(--bc) / 0.45);
        text-transform: uppercase;
        letter-spacing: 0.08em;
        margin-bottom: 0.5rem;
      }
    `,
  ],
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
  protected readonly employeeExcludeEmails = computed(() => {
    const email = this.value()?.employeeValue?.email;
    return email ? [email] : [];
  });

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
      case 'Date':
        return !!normalizeDateOnlyString(v.dateValue);
      case 'Employee':
        return !!v.employeeValue?.id && !!v.employeeValue.email;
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

  protected onDateChange(event: Event) {
    const val = normalizeDateOnlyString((event.target as HTMLInputElement).value);
    this.valueChange.emit({
      customFieldDefinitionId: this.field().id,
      dateValue: val || undefined,
    });
  }

  protected onEmployeeSelected(user: {
    id: string;
    email: string;
    displayName: string;
    jobTitle?: string;
    department?: string;
    officeLocation?: string;
    photoUrl?: string;
  }) {
    this.valueChange.emit({
      customFieldDefinitionId: this.field().id,
      employeeValue: {
        id: user.id,
        email: user.email,
        displayName: user.displayName,
        jobTitle: user.jobTitle,
        department: user.department,
        officeLocation: user.officeLocation,
        photoUrl: user.photoUrl,
      },
    });
  }

  protected clearEmployeeSelection() {
    this.valueChange.emit({
      customFieldDefinitionId: this.field().id,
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
