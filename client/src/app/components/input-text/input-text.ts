import { Component, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

@Component({
  selector: 'app-input-text',
  imports: [],
  template: `
    <input
      type="text"
      [name]="name()"
      [id]="id()"
      [disabled]="isDisabled()"
      [value]="value()"
      (input)="handleInput($event)"
      (blur)="handleTouch()"
      class="input"
    />
  `,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => InputText),
      multi: true,
    },
  ],
})
export class InputText implements ControlValueAccessor {
  disabled = input<boolean>(false);
  name = input.required<string>();
  id = input.required<string>();
  placeholder = input('');

  protected readonly value = signal('');
  protected readonly isDisabled = signal(false);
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
