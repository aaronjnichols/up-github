import {
  ChangeDetectionStrategy,
  Component,
  computed,
  CUSTOM_ELEMENTS_SCHEMA,
  ElementRef,
  input,
  OnDestroy,
  OnInit,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { ControlValueAccessor } from '@angular/forms';
import 'cally';
import { endOfDay, format, formatDate, startOfDay } from 'date-fns';
import { createActor, setup } from 'xstate';

const machine = setup({
  types: {
    context: {} as {
      prompt: string;
      startDate: Date | null;
      endDate: Date | null;
    },
    events: {} as
      | { type: 'startDateSelected'; startDate: Date }
      | { type: 'endDateSelected'; endDate: Date },
  },
}).createMachine({
  id: 'dateRangePicker',
  initial: 'SelectingStartDate',
  context: {
    prompt: '',
    startDate: null,
    endDate: null,
  },
  states: {
    SelectingStartDate: {
      entry: (ctx) => {
        ctx.context.prompt = 'Select the Start Date';
      },
      on: {
        startDateSelected: {
          target: 'SelectingEndDate',
          actions: ({ context, event }) => {
            context.startDate = event.startDate;
          },
        },
      },
    },
    SelectingEndDate: {
      entry: (ctx) => {
        ctx.context.prompt = 'Select the End Date';
      },
      on: {
        endDateSelected: {
          target: 'DateRangeSelected',
          actions: ({ context, event }) => {
            context.endDate = event.endDate;

            if (context.startDate && context.startDate > context.endDate) {
              const selectedStartDate = context.startDate;
              context.startDate = context.endDate;
              context.endDate = selectedStartDate;
            }
          },
        },
      },
    },
    DateRangeSelected: {
      entry: (ctx) => {
        ctx.context.prompt = '';
      },
      on: {
        startDateSelected: {
          target: 'SelectingEndDate',
          actions: ({ context, event }) => {
            context.startDate = event.startDate;
          },
        },
      },
    },
  },
});

@Component({
  selector: 'app-date-range-picker',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      popovertarget="cally-popover1"
      class="input input-border"
      id="cally1"
      style="anchor-name:--cally1"
    >
      {{ selectedDateText() }}
    </button>
    <div
      #popover
      popover
      id="cally-popover1"
      class="dropdown bg-base-100 rounded-box shadow-lg"
      style="position-anchor:--cally1"
    >
      <calendar-range
        class="cally"
        [value]="value()"
        [attr.min]="formattedMinDate()"
        [attr.max]="formattedMaxDate()"
        (change)="complete()"
        (rangestart)="startDateSelected($event)"
        (rangeend)="endDateSelected($event)"
        [showOutsideDays]="true"
      >
        <svg
          aria-label="Previous"
          class="fill-current size-4"
          slot="previous"
          xmlns="http://www.w3.org/2000/svg"
          viewBox="0 0 24 24"
        >
          <path d="M15.75 19.5 8.25 12l7.5-7.5"></path>
        </svg>
        <svg
          aria-label="Next"
          class="fill-current size-4"
          slot="next"
          xmlns="http://www.w3.org/2000/svg"
          viewBox="0 0 24 24"
        >
          <path d="m8.25 4.5 7.5 7.5-7.5 7.5"></path>
        </svg>
        <calendar-month></calendar-month>
      </calendar-range>
      @if (prompt()) {
        <div class="px-4 py-2">
          <span class="text-base-content text-xs">{{ prompt() }}</span>
        </div>
      }
    </div>
  `,
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
})
export class DateRangePicker implements OnInit, OnDestroy, ControlValueAccessor {
  private popoverRef = viewChild.required<ElementRef<HTMLElement>>('popover');

  public placeholder = input('Select a Date Range');
  // eslint-disable-next-line @angular-eslint/no-input-rename
  public initialStartDate = input<Date | null>(null, { alias: 'startDate' });
  // eslint-disable-next-line @angular-eslint/no-input-rename
  public initialEndDate = input<Date | null>(null, { alias: 'endDate' });
  public minDate = input<Date | null>(null);
  public maxDate = input<Date | null>(null);

  public dateRangeSelected = output<{ startDate: Date; endDate: Date }>();

  protected formattedMinDate = computed(() => {
    return this.minDate() !== null ? formatDate(this.minDate()!, 'yyyy-MM-dd') : '';
  });
  protected formattedMaxDate = computed(() => {
    return this.maxDate() !== null ? formatDate(this.maxDate()!, 'yyyy-MM-dd') : '';
  });
  protected value = signal('');
  protected prompt = signal('');
  public startDate = signal<Date | null>(null);
  public endDate = signal<Date | null>(null);
  protected isDisabled = signal(false);
  protected actor = createActor(machine);
  protected selectedDateText = signal('');

  private onModelChange: (value: boolean) => void = () => {
    /* noop */
  };
  private onModelTouched: () => void = () => {
    /* noop */
  };

  ngOnInit(): void {
    this.selectedDateText.set(this.placeholder());

    this.actor.subscribe((snapshot) => {
      this.prompt.set(snapshot.context.prompt);
      this.startDate.set(snapshot.context.startDate);
      this.endDate.set(snapshot.context.endDate);

      if (snapshot.context.startDate && snapshot.context.endDate) {
        this.selectedDateText.set(
          `${format(snapshot.context.startDate, 'MM/dd/yyyy')} - ${format(snapshot.context.endDate, 'MM/dd/yyyy')}`,
        );
        this.value.set(
          `${format(snapshot.context.startDate, 'yyyy-MM-dd')}/${format(snapshot.context.endDate, 'yyyy-MM-dd')}`,
        );
      }
    });

    this.actor.start();
    const initialStartDate = this.initialStartDate();
    const initialEndDate = this.initialEndDate();

    if (initialStartDate && initialEndDate) {
      this.actor.send({
        type: 'startDateSelected',
        startDate: initialStartDate,
      });
      this.actor.send({
        type: 'endDateSelected',
        endDate: initialEndDate,
      });
    }
  }

  ngOnDestroy(): void {
    this.actor.stop();
  }

  startDateSelected(e: unknown) {
    const customEvent = e as CustomEvent<Date>;
    const startDate = startOfDay(
      new Date(
        customEvent.detail.getUTCFullYear(),
        customEvent.detail.getUTCMonth(),
        customEvent.detail.getUTCDate(),
      ),
    );

    this.actor.send({
      type: 'startDateSelected',
      startDate: startDate,
    });
  }

  endDateSelected(e: unknown) {
    const customEvent = e as CustomEvent<Date>;
    const endDate = endOfDay(
      new Date(
        customEvent.detail.getUTCFullYear(),
        customEvent.detail.getUTCMonth(),
        customEvent.detail.getUTCDate(),
      ),
    );

    this.actor.send({
      type: 'endDateSelected',
      endDate: endDate,
    });
  }

  complete() {
    const startDate = this.startDate();
    const endDate = this.endDate();

    if (startDate && endDate) {
      this.dateRangeSelected.emit({ startDate, endDate });
      this.popoverRef().nativeElement.hidePopover();
    }
  }

  writeValue(obj: string): void {
    if (obj) {
      this.value.set(obj);
    }
  }

  registerOnChange(fn: (value: boolean) => void): void {
    this.onModelChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onModelTouched = fn;
  }

  setDisabledState?(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
  }
}
