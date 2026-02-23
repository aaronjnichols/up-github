import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PTOTables } from 'app/modules/pto/components/pto-tables/pto-tables';

describe('PTOTables', () => {
  let component: PTOTables;
  let fixture: ComponentFixture<PTOTables>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PTOTables],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PTOTables);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should format UTC-midnight request dates without shifting to the prior day', () => {
    const requestDateCol = component.pendingColDef.find((x) => x.field === 'requestDate');
    const utcMidnight = Date.UTC(2025, 0, 1, 0, 0, 0);
    const valueFormatter = requestDateCol?.valueFormatter;
    const tooltipValueGetter = requestDateCol?.tooltipValueGetter;
    expect(typeof valueFormatter).toBe('function');
    expect(typeof tooltipValueGetter).toBe('function');
    if (typeof valueFormatter !== 'function' || typeof tooltipValueGetter !== 'function') {
      throw new Error('Expected requestDate column formatters to be functions.');
    }
    const formattedDate = valueFormatter({ value: utcMidnight } as never);
    const expectedDate = new Date(utcMidnight).toLocaleDateString(undefined, { timeZone: 'UTC' });
    const tooltip = tooltipValueGetter({
      data: { requestDate: utcMidnight },
    } as never);
    const expectedTime = new Date(utcMidnight).toLocaleTimeString([], {
      hour: '2-digit',
      minute: '2-digit',
      timeZone: 'UTC',
    });

    expect(formattedDate).toBe(expectedDate);
    expect(tooltip).toBe(`Requested at: ${expectedTime}`);
  });

  it('should set selected table and open fullscreen modal', () => {
    component.openFullScreenTable('approved');

    expect(component.selectedTable()).toBe('approved');
    expect(component.fullScreenVisible()).toBe(true);
  });
});
