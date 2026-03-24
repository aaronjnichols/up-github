import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  forwardRef,
  inject,
  input,
  numberAttribute,
  output,
  signal,
} from '@angular/core';
import { ControlValueAccessor, FormControl, NG_VALUE_ACCESSOR } from '@angular/forms';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-textarea',
  imports: [],
  host: {
    '[attr.id]': 'null',
    '[attr.name]': 'null',
    '[attr.label]': 'null',
    '[attr.placeholder]': 'null',
    '[attr.type]': 'null',
  },
  template: `
    <div class="w-full">
      @if (label()) {
        <label class="label" [for]="textAreaId()">
          <span>{{ label() }}</span>
          @if (isFieldRequired()) {
            <span class="text-error">*</span>
          }
        </label>
      }
      <textarea
        [id]="textAreaId()"
        [name]="name()"
        [rows]="rows()"
        [disabled]="isDisabled()"
        [value]="value()"
        [placeholder]="placeholder()"
        [attr.title]="title()"
        [class.textarea-error]="
          formControl()?.invalid && (formControl()?.dirty || formControl()?.touched)
        "
        (input)="handleInput($event)"
        (blur)="handleTouch()"
        class="textarea-bordered textarea w-full"></textarea>
      @if (formControl()?.invalid && (formControl()?.dirty || formControl()?.touched)) {
        <div class="text-xs text-error">
          {{ getErrorMessage() }}
        </div>
      }
    </div>
  `,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => TextArea),
      multi: true,
    },
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TextArea implements ControlValueAccessor {
  private readonly elementIdService = inject(ElementIdService);
  private readonly fallbackId = this.elementIdService.generateId();

  readonly name = input<string>();
  readonly formControl = input<FormControl>();
  readonly id = input<string>();
  readonly placeholder = input('');
  readonly label = input<string>('');
  readonly title = input<string>('');
  readonly required = input(false, { transform: booleanAttribute });
  readonly patternError = input<string>('Invalid format');
  readonly rows = input(4, { transform: numberAttribute });

  readonly generatedId = output<string>();

  protected readonly value = signal('');
  protected readonly isDisabled = signal(false);

  protected textAreaId = computed(() => {
    const id = this.id() ?? this.fallbackId;
    this.generatedId.emit(id);
    return id;
  });

  protected isFieldRequired = computed(() => {
    return (
      this.required() ||
      this.formControl()?.hasValidator((c) => (c.errors?.['required'] ? { required: true } : null))
    );
  });

  protected getErrorMessage() {
    const control = this.formControl();

    if (!control) return '';

    if (control.errors) {
      if (control.errors['required']) {
        return 'This field is required';
      }
      if (control.errors['minlength']) {
        const requiredLength = control.errors['minlength'].requiredLength;
        return `Minimum length is ${requiredLength} characters`;
      }
      if (control.errors['pattern']) {
        return this.patternError();
      }
    }
    return '';
  }

  private onModelChange: (value: string) => void = () => {
    /* noop */
  };
  private onModelTouched: () => void = () => {
    /* noop */
  };

  protected handleInput(event: Event) {
    const newValue = (event.target as HTMLTextAreaElement).value;
    this.value.set(newValue);
    this.onModelChange(newValue);
  }

  protected handleTouch() {
    this.onModelTouched();
  }

  writeValue(value: string): void {
    this.value.set(value);
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onModelChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onModelTouched = fn;
  }

  setDisabledState?(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
  }
}
