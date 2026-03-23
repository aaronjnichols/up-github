import {
  AfterViewInit,
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  forwardRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { ControlValueAccessor, FormControl, NG_VALUE_ACCESSOR, Validators } from '@angular/forms';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-input-text',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[attr.id]': 'null',
    '[attr.name]': 'null',
    '[attr.label]': 'null',
    '[attr.placeholder]': 'null',
    '[attr.type]': 'null',
  },
  template: `
    <div class="w-full" [class]="containerClasses()">
      @if (label()) {
        <label class="label" [for]="inputId()">
          <span>{{ label() }}</span>
          @if (isFieldRequired()) {
            <span class="text-error" title="This field is required">*</span>
          }
        </label>
      }
      <input
        #inputElement
        [type]="type()"
        [name]="inputName()"
        [id]="inputId()"
        [disabled]="disabled() || isDisabled()"
        [value]="value()"
        [placeholder]="placeholder()"
        [class.input-error]="formControl()?.invalid && formControl()?.touched"
        [autocomplete]="autocomplete()"
        (input)="handleInput($event)"
        (blur)="handleTouch()"
        class="input-bordered input w-full"
        [class]="inputClasses()" />
      @if (formControl()?.invalid && formControl()?.touched) {
        <div class="text-xs text-error">{{ getErrorMessage() }}</div>
      }
    </div>
  `,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => InputText),
      multi: true,
    },
  ],
})
export class InputText implements ControlValueAccessor, AfterViewInit {
  private readonly elementIdService = inject(ElementIdService);
  private readonly fallbackId = this.elementIdService.generateId();

  readonly inputElement = viewChild<ElementRef<HTMLInputElement>>('inputElement');

  formControl = input<FormControl>();
  id = input<string>();
  label = input<string>('');
  name = input<string>();
  emailError = input<string>('Please enter a valid email address');
  patternError = input<string>('Invalid format');
  placeholder = input('');
  type = input<'text' | 'email' | 'number'>('text');
  containerClasses = input<string>('');
  inputClasses = input<string>('');
  autocomplete = input<string>('off');
  disabled = input(false, { transform: booleanAttribute });
  required = input(false, { transform: booleanAttribute });
  autofocus = input(false, { transform: booleanAttribute });

  generatedId = output<string>();

  protected readonly value = signal('');
  protected readonly isDisabled = signal(false);

  inputId = computed(() => {
    const id = this.id() ?? this.fallbackId;
    this.generatedId.emit(id);
    return id;
  });

  inputName = computed(() => {
    return this.name() ?? this.inputId();
  });

  isFieldRequired = computed(() => {
    return this.required() || this.formControl()?.hasValidator(Validators.required);
  });

  getErrorMessage() {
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
      if (control.errors['maxlength']) {
        const requiredLength = control.errors['maxlength'].requiredLength;
        return `Maximum length is ${requiredLength} characters`;
      }
      if (control.errors['email']) {
        return this.emailError();
      }
      if (control.errors['pattern']) {
        return this.patternError();
      }
    }
    return '';
  }

  ngAfterViewInit() {
    if (this.autofocus()) {
      setTimeout(() => {
        this.inputElement()?.nativeElement.focus();
      }, 0);
    }
  }

  private onModelChange: (value: string) => void = () => {
    /* noop */
  };
  private onModelTouched: () => void = () => {
    /* noop */
  };

  handleInput(event: Event) {
    const newValue = (event.target as HTMLInputElement).value;
    this.value.set(newValue);
    this.onModelChange(newValue);
  }

  handleTouch() {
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
