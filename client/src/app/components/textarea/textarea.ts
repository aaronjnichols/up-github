import {
  ChangeDetectionStrategy,
  Component,
  computed,
  forwardRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { ControlValueAccessor, FormControl, NG_VALUE_ACCESSOR } from '@angular/forms';
import { ElementIdService } from '../../services/element-id-service';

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
        <label class="label" [for]="id()">
          <span class="label-text">{{ label() }}</span>
          @if (required()) {
            <span class="text-error">*</span>
          }
        </label>
      }
      <textarea
        [id]="textAreaId()"
        [name]="name()"
        [disabled]="isDisabled()"
        [value]="value()"
        [placeholder]="placeholder()"
        [attr.title]="title()"
        [class.textarea-error]="
          formControl()?.invalid && (formControl()?.dirty || formControl()?.touched)
        "
        (input)="handleInput($event)"
        (blur)="handleTouch()"
        class="textarea textarea-bordered w-full"
      ></textarea>
      @if (formControl()?.invalid && (formControl()?.dirty || formControl()?.touched)) {
        <div class="text-error text-xs">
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

  readonly name = input<string>();
  readonly formControl = input<FormControl>();
  readonly id = input<string>();
  readonly placeholder = input('');
  readonly label = input<string>('');
  readonly title = input<string>('');
  readonly required = input<boolean>(false);
  readonly patternError = input<string>('Invalid format');

  readonly generatedId = output<string>();

  protected readonly value = signal('');
  protected readonly isDisabled = signal(false);

  protected textAreaId = computed(() => {
    const id = this.id() ?? this.elementIdService.generateId();
    this.generatedId.emit(id);
    return id;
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
