import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CalendarRequestDetails } from 'app/modules/pto/components/calendar-request-details/calendar-request-details';

describe('CalendarRequestDetails', () => {
  let component: CalendarRequestDetails;
  let fixture: ComponentFixture<CalendarRequestDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CalendarRequestDetails],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CalendarRequestDetails);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
