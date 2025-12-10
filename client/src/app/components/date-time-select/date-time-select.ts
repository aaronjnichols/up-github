import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { formatDate } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';

@Component({
  selector: 'app-date-time-select',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col gap-2 rounded-lg bg-base-100">
      <div>
        <label class="block font-medium" for="startDate">Start Date</label>
        <div class="flex gap-2">
          <input
            id="startDate"
            type="date"
            class="input input-bordered w-full"
            [min]="minimumStartDate()"
            [value]="startDate()"
            (input)="updateStartDate($event.target.value)"
          />
          <input
            type="time"
            class="input input-bordered w-full"
            [value]="startTime()"
            (input)="updateStartTime($event.target.value)"
          />
        </div>
      </div>
      <div>
        <label class="block font-medium" for="endDate">End Date</label>
        <div class="flex gap-2">
          <input
            id="endDate"
            type="date"
            class="input input-bordered w-full"
            [min]="minimumStartDate()"
            [value]="endDate()"
            (input)="updateEndDate($event.target.value)"
          />
          <input
            type="time"
            class="input input-bordered w-full"
            [value]="endTime()"
            (input)="updateEndTime($event.target.value)"
          />
        </div>
      </div>
    </div>
  `,
})
export class DateTimeSelect implements OnInit {
  initialStartDate = input<number>();
  initialStartTime = input<string>();
  initialEndDate = input<number>();
  initialEndTime = input<string>();
  initialMinimumStartDate = input<number>(new Date().getTime());

  minimumStartDate = signal<string>(
    formatDate(
      new Date(this.initialMinimumStartDate()).toLocaleDateString(),
      'yyyy-MM-dd',
      'en-US',
    ),
  );
  startDate = signal<string>(this.minimumStartDate());
  startTime = signal<string>('08:00');
  endDate = signal<string>(this.minimumStartDate());
  endTime = signal<string>('17:00');

  datesChanged = output<{ start: number; end: number; startTime: string; endTime: string }>();

  private startDateTime = computed(() => {
    return this.dateToUnix(this.startDate(), this.startTime());
  });

  private endDateTime = computed(() => {
    return this.dateToUnix(this.endDate(), this.endTime());
  });

  ngOnInit(): void {
    if (this.initialStartDate() && !isNaN(this.initialStartDate()!)) {
      const start = new Date(this.initialStartDate()!);
      this.startDate.set(this.unixToDate(start));
      this.startTime.set(this.unixToTime(start));
    } else if (this.initialStartDate()) {
      this.startTime.set(this.initialStartTime()!);
    }

    if (this.initialEndDate() != null) {
      const end = new Date(this.initialEndDate()!);
      this.endDate.set(this.unixToDate(end));
      this.endTime.set(this.unixToTime(end));
    } else if (this.initialEndDate()) {
      this.endTime.set(this.initialEndTime()!);
    }

    this.datesChanged.emit({
      start: this.startDateTime(),
      end: this.endDateTime(),
      startTime: this.startTime(),
      endTime: this.endTime(),
    });
  }

  private dateToUnix(date: string, time: string): number {
    if (!date) {
      return NaN;
    }
    const [year, mon, day] = date.split('-').map((x) => Number(x));
    const [hour, min] = (time ?? '00:00').split(':').map((x) => Number(x));
    return new Date(year, mon - 1, day, hour, min).getTime();
  }

  private unixToDate(date: Date): string {
    return `${date.getFullYear()}-${this.pad(date.getMonth() + 1)}-${this.pad(date.getDate())}`;
  }

  private unixToTime(date: Date): string {
    return `${this.pad(date.getHours())}:${this.pad(date.getMinutes())}`;
  }

  // formats single-digit dates/times
  private pad(num: number) {
    return num < 10 ? `0${num}` : `${num}`;
  }

  updateStartDate(value: string) {
    this.startDate.set(value);
    this.syncEndDateToStartDate();
  }

  updateStartTime(value: string) {
    this.startTime.set(value);
    this.syncEndDateToStartDate();
  }

  updateEndDate(value: string) {
    this.endDate.set(value);
    this.syncStartDateToEndDate();
  }

  updateEndTime(value: string) {
    this.endTime.set(value);
    this.syncStartDateToEndDate();
  }

  private syncStartDateToEndDate() {
    const start = this.startDateTime();
    const end = this.endDateTime();

    if (start > end) {
      this.startDate.set(this.endDate());
    }

    if (this.startTime() >= this.endTime()) {
      if (new Date(this.startDate()) >= new Date(this.endDate())) {
        this.startTime.set(this.endTime());
      }
    }

    this.datesChanged.emit({
      start: this.startDateTime(),
      end: this.endDateTime(),
      startTime: this.startTime(),
      endTime: this.endTime(),
    });
  }

  private syncEndDateToStartDate() {
    const start = this.startDateTime();
    const end = this.endDateTime();

    if (start > end) {
      this.endDate.set(this.startDate());
    }

    if (this.startTime() >= this.endTime()) {
      if (new Date(this.startDate()) >= new Date(this.endDate())) {
        this.endTime.set(this.startTime());
      }
    }

    this.datesChanged.emit({
      start: this.startDateTime(),
      end: this.endDateTime(),
      startTime: this.startTime(),
      endTime: this.endTime(),
    });
  }
}
