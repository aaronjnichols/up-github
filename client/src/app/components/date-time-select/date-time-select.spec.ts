import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DateTimeSelect } from 'app/components/date-time-select/date-time-select';

describe('DateTimeSelect', () => {
  let component: DateTimeSelect;
  let fixture: ComponentFixture<DateTimeSelect>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DateTimeSelect],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(DateTimeSelect);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('emits datesChanged when inputs change', () => {
    let emitted: { start: number; end: number; startTime: string; endTime: string } | null = null;
    const sub = component.datesChanged.subscribe((x) => (emitted = x));

    component.updateStartDate('2025-01-01');
    component.updateStartTime('08:00');
    component.updateEndDate('2025-01-01');
    component.updateEndTime('17:00');

    fixture.detectChanges();

    expect(emitted).not.toBeNull();
    expect(typeof emitted!.start).toBe('number');
    expect(typeof emitted!.end).toBe('number');
    expect(emitted!.startTime).toBe('08:00');
    expect(emitted!.endTime).toBe('17:00');

    sub.unsubscribe?.();
  });
});
