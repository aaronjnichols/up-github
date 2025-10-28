import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';

import { CalendarRequestDetails } from './calendar-request-details';

describe('CalendarRequestDetails', () => {
  let component: CalendarRequestDetails;
  let fixture: ComponentFixture<CalendarRequestDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CalendarRequestDetails],
      providers: [
        provideZonelessChangeDetection(),
      ],
    })
    .compileComponents();

    fixture = TestBed.createComponent(CalendarRequestDetails);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
