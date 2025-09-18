import { Component, forwardRef, input, OnInit, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

@Component({
  selector: 'app-checkbox',
  imports: [],
  template: `
    <input
      type="checkbox"
      [name]="name()"
      [id]="id()"
      [checked]="_checked()"
      [disabled]="_isDisabled()"
      (change)="handleChange()"
      class="checkbox"
    />
  `,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => Checkbox),
      multi: true,
    },
  ],
})
export class Checkbox implements ControlValueAccessor, OnInit {
  checked = input<boolean>(false);
  disabled = input<boolean>(false);
  name = input.required<string>();
  id = input.required<string>();

  protected readonly _checked = signal<boolean>(false);
  protected readonly _isDisabled = signal(false);
  private onModelChange: (value: boolean) => void = () => {
    /* noop */
  };
  private onModelTouched: () => void = () => {
    /* noop */
  };

  ngOnInit(): void {
    this._checked.set(this.checked());
  }

  handleChange() {
    this._checked.set(!this.checked());
    this.onModelChange(this.checked());
  }

  writeValue(value: boolean | null | undefined): void {
    this._checked.set(!!value);
  }

  registerOnChange(fn: (value: boolean) => void): void {
    this.onModelChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onModelTouched = fn;
  }

  setDisabledState?(isDisabled: boolean): void {
    this._isDisabled.set(isDisabled);
  }
}
