import { Component, effect, forwardRef, input, OnInit, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

@Component({
  selector: 'app-checkbox',
  imports: [],
  host: {
    class: 'flex items-center gap-2 text-base',
  },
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
    <label
      for="{{ id() }}"
      [class.cursor-not-allowed]="_isDisabled()"
      [class.text-base-content-300]="_isDisabled()"
      >{{ label() }}</label
    >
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
  label = input<string>('');

  protected readonly _checked = signal<boolean>(false);
  protected readonly _isDisabled = signal<boolean>(false);

  private onModelChange: (value: boolean) => void = () => {
    /* noop */
  };
  private onModelTouched: () => void = () => {
    /* noop */
  };

  constructor() {
    effect(() => {
      this._isDisabled.set(this.disabled());
    });
  }

  ngOnInit(): void {
    this._checked.set(this.checked());
    this._isDisabled.set(this.disabled());
  }

  handleChange() {
    this._checked.set(!this._checked());
    this.onModelChange(this._checked());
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
