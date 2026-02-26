import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  forwardRef,
  inject,
  input,
  model,
  signal,
  viewChild,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-date-picker',
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => DatePicker),
      multi: true,
    },
  ],
  host: {
    class: 'block',
    '[attr.id]': 'null',
  },
  template: `
    <input
      #input
      [id]="effectiveId()"
      type="date"
      [value]="value()"
      (change)="onDateChange($event)"
      [min]="min()"
      [max]="max()"
      class="input-bordered input w-full" />
  `,
})
export class DatePicker implements ControlValueAccessor {
  private readonly elementIdService = inject(ElementIdService);

  /**
   * The ID for the input element
   */
  readonly id = input<string>('');

  /**
   * The currently selected date in ISO-8601 format (YYYY-MM-DD)
   */
  readonly value = model<string>('');

  /**
   * The earliest selectable date in ISO-8601 format (YYYY-MM-DD)
   */
  readonly min = input<string>('');

  /**
   * The latest selectable date in ISO-8601 format (YYYY-MM-DD)
   */
  readonly max = input<string>('');

  /**
   * The locale for date formatting. Uses browser locale if not set.
   */
  readonly locale = input<string | undefined>(undefined);

  private readonly inputElement = viewChild<ElementRef<HTMLInputElement>>('input');

  protected readonly generatedId = signal(this.elementIdService.generateId());
  protected readonly effectiveId = computed(() => this.id() || this.generatedId());

  private readonly onChangeFn: ((value: string) => void)[] = [];
  private readonly onTouchedFn: (() => void)[] = [];

  public showPicker(): void {
    const el = this.inputElement()?.nativeElement;
    if (el) {
      if (typeof el.showPicker === 'function') {
        try {
          el.showPicker();
        } catch {
          // Fallback if showPicker is blocked by browser security (no user gesture)
          el.focus();
        }
      } else {
        el.focus();
      }
    }
  }

  protected onDateChange(event: Event): void {
    const target = event.target as HTMLInputElement;
    const newValue = target.value;
    this.value.set(newValue);
    this.onChangeFn.forEach((fn) => fn(newValue));
  }

  writeValue(value: string): void {
    this.value.set(value || '');
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChangeFn.push(fn);
  }

  registerOnTouched(fn: () => void): void {
    this.onTouchedFn.push(fn);
  }

  setDisabledState(): void {
    // Native input handles disabled state natively
  }
}
