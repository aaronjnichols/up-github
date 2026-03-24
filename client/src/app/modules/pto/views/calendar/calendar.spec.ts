import { provideZonelessChangeDetection, signal, WritableSignal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { routes } from 'app/app.routes';
import { Store } from 'app/modules/pto/services/store';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { Calendar } from 'app/modules/pto/views/calendar/calendar';
import { vi } from 'vitest';

type StoreMock = {
  approvedRequests: WritableSignal<PTORequest[]>;
  currentEmployee: WritableSignal<PTOEmployee>;
  historicalRequests: WritableSignal<PTOHistory[]>;
  holidays: WritableSignal<PTOHoliday[]>;
  isAdmin: WritableSignal<boolean>;
  isDirector: WritableSignal<boolean>;
  isSupervisor: WritableSignal<boolean>;
  loading: WritableSignal<boolean>;
  pendingRequests: WritableSignal<PTORequest[]>;
  loadCalendarData: ReturnType<typeof vi.fn>;
  loadDownstreamDirectorData: ReturnType<typeof vi.fn>;
  loadTeamCalendarData: ReturnType<typeof vi.fn>;
};

describe('Calendar', () => {
  let component: Calendar;
  let fixture: ComponentFixture<Calendar>;
  let storeMock: StoreMock;

  const currentEmployee: PTOEmployee = {
    employeeNumber: '123',
    firstName: 'Test',
    lastName: 'User',
    email: 'test.user@atwell.com',
    supervisorNumber: '999',
    supervisorFirstName: 'Supervisor',
    supervisorLastName: 'User',
    status: 'Active',
    office: 'HQ',
    ptoAccrualRate: 0,
    ptoBalance: 0,
    ytdptoTaken: 0,
    ytdptoStandard: 0,
    ytdptoOther: 0,
    ytdHolidaysTaken: 0,
    utilizationTarget: 0,
    utilizationActual: 0,
    utilizationDelta: 0,
    ptoPercentOfStandard: 0,
    ptoScheduled: 0,
    ptoUsedAndScheduled: 0,
    ptoRequests: [],
  };

  beforeEach(async () => {
    storeMock = {
      approvedRequests: signal([]),
      currentEmployee: signal(currentEmployee),
      historicalRequests: signal([]),
      holidays: signal([]),
      isAdmin: signal(false),
      isDirector: signal(false),
      isSupervisor: signal(false),
      loading: signal(false),
      pendingRequests: signal([]),
      loadCalendarData: vi.fn(),
      loadDownstreamDirectorData: vi.fn(),
      loadTeamCalendarData: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [Calendar],
      providers: [
        provideRouter(routes),
        provideZonelessChangeDetection(),
        { provide: Store, useValue: storeMock as unknown as Store },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Calendar);
    component = fixture.componentInstance;
    fixture.detectChanges();
    storeMock.loadCalendarData.mockClear();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load team events using manager employee number', () => {
    component.currentDataSet.set('core');

    component.loadDownstreamData(true);

    expect(storeMock.loadTeamCalendarData).toHaveBeenCalledWith('999');
    expect(component.currentDataSet()).toBe('downstream');
  });

  it('should return to core calendar data when team events are toggled off', () => {
    component.currentDataSet.set('downstream');

    component.loadDownstreamData(false);

    expect(storeMock.loadCalendarData).toHaveBeenCalledTimes(1);
    expect(component.currentDataSet()).toBe('core');
  });

  it('should load downstream events when director toggle is enabled', () => {
    storeMock.isDirector.set(true);
    component.currentDataSet.set('core');

    component.loadDirectorDownstreamData(true);

    expect(storeMock.loadDownstreamDirectorData).toHaveBeenCalledTimes(1);
    expect(component.currentDataSet()).toBe('director');
  });

  it('should not load team events when downstream no is clicked while already in core mode', () => {
    component.currentDataSet.set('core');

    component.loadDownstreamData(false);

    expect(storeMock.loadTeamCalendarData).not.toHaveBeenCalled();
    expect(storeMock.loadCalendarData).not.toHaveBeenCalled();
    expect(component.currentDataSet()).toBe('core');
  });

  it('should return to core state when director no is clicked while team downstream is active', () => {
    storeMock.isDirector.set(true);
    component.currentDataSet.set('downstream');

    component.loadDirectorDownstreamData(false);

    expect(storeMock.loadCalendarData).toHaveBeenCalledTimes(1);
    expect(component.currentDataSet()).toBe('core');
  });

  it('should return to core state when team no is clicked while director downstream is active', () => {
    component.currentDataSet.set('director');

    component.loadDownstreamData(false);

    expect(storeMock.loadCalendarData).toHaveBeenCalledTimes(1);
    expect(component.currentDataSet()).toBe('core');
  });

  it('should normalize UTC-midnight request event dates for calendar rendering', () => {
    const utcMidnightStart = Date.UTC(2025, 0, 1, 0, 0, 0);
    const utcMidnightEnd = Date.UTC(2025, 0, 2, 0, 0, 0);
    storeMock.pendingRequests.set([
      {
        id: 1,
        employeeNumber: '123',
        firstName: 'Test',
        lastName: 'User',
        email: 'test.user@atwell.com',
        supervisorNumber: '999',
        supervisorFirstName: 'Supervisor',
        supervisorLastName: 'User',
        requestDate: utcMidnightStart,
        startDate: utcMidnightStart,
        endDate: utcMidnightEnd,
        totalHours: 8,
        employeeNotes: '',
        isApproved: false,
        approvedBy: null,
        approvedDate: null,
        approvedNotes: null,
        isDeleted: false,
        deletedBy: null,
        deletedDate: null,
        deletedNotes: null,
      },
    ]);
    const events = component.calendarOptions().events as { start: Date; end: Date }[];
    const requestEvent = events[0];
    const expectedStart = utcMidnightStart + new Date(utcMidnightStart).getTimezoneOffset() * 60000;
    const expectedEnd = utcMidnightEnd + new Date(utcMidnightEnd).getTimezoneOffset() * 60000;

    expect(requestEvent.start.getTime()).toBe(expectedStart);
    expect(requestEvent.end.getTime()).toBe(expectedEnd);
  });
});
