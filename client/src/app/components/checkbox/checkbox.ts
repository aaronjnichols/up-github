import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  forwardRef,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-checkbox',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[attr.id]': 'null',
    '[attr.name]': 'null',
    '[attr.label]': 'null',
    '[attr.placeholder]': 'null',
    '[attr.type]': 'null',
    class: 'flex items-center gap-2 text-base',
  },
  template: `
    <input
      type="checkbox"
      [name]="inputName()"
      [id]="inputId()"
      [checked]="_checked()"
      [disabled]="_isDisabled()"
      (change)="handleChange()"
      class="checkbox" />
    <label
      [for]="inputId()"
      [class.cursor-pointer]="!_isDisabled()"
      [class.cursor-not-allowed]="_isDisabled()"
      [class.text-base-content-100]="_isDisabled()">
      {{ label() }}
    </label>
  `,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => Checkbox),
      multi: true,
    },
  ],
})
export class Checkbox implements ControlValueAccessor {
  private readonly elementIdService = inject(ElementIdService);

  name = input<string>();
  id = input<string>();
  label = input<string>('');
  checked = input<boolean | undefined>(undefined);

  generatedId = output<string>();
  checkedChange = output<boolean>();

  protected readonly _checked = signal<boolean>(false);
  protected readonly _isDisabled = signal<boolean>(false);

  constructor() {
    effect(() => {
      const val = this.checked();
      if (val !== undefined) {
        untracked(() => this._checked.set(val));
      }
    });
  }

  inputId = computed(() => {
    if (this.id()) return this.id();

    const id = this.elementIdService.generateId();
    this.generatedId.emit(id);
    return id;
  });

  inputName = computed(() => {
    return this.name() ?? this.inputId();
  });

  private onModelChange: (value: boolean) => void = () => {
    /* noop */
  };
  private onModelTouched: () => void = () => {
    /* noop */
  };

  handleChange() {
    this._checked.set(!this._checked());
    this.onModelChange(this._checked());
    this.checkedChange.emit(this._checked());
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
