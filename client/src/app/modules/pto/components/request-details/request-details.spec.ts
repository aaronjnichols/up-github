import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RequestDetails } from 'app/modules/pto/components/request-details/request-details';

describe('RequestDetails', () => {
  let component: RequestDetails;
  let fixture: ComponentFixture<RequestDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RequestDetails],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RequestDetails);
    component = fixture.componentInstance;
  });

  it('should create with a fake selectedRequestData id', () => {
    fixture.componentRef.setInput('selectedRequestData', { id: 1 });
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should format UTC-midnight timestamps as date-only in UTC', () => {
    const utcMidnight = Date.UTC(2025, 0, 1, 0, 0, 0);
    const expected = new Date(utcMidnight).toLocaleDateString(undefined, { timeZone: 'UTC' });

    expect(component.getDateString(utcMidnight)).toBe(expected);
  });

  it('should include local time when timestamp is not UTC-midnight', () => {
    const timestamp = Date.UTC(2025, 0, 1, 15, 30, 0);
    const expected = `${new Date(timestamp).toLocaleDateString()} ${new Date(
      timestamp,
    ).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}`;

    expect(component.getDateString(timestamp)).toBe(expected);
  });
});
