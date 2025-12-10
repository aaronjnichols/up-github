import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CalendarTourDriver } from 'app/modules/pto/components/calendar-tour-driver/calendar-tour-driver';

describe('CalendarTourDriver', () => {
  let component: CalendarTourDriver;
  let fixture: ComponentFixture<CalendarTourDriver>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CalendarTourDriver],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CalendarTourDriver);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
