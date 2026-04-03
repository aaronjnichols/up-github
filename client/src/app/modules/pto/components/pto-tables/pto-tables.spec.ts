import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PTOTables } from 'app/modules/pto/components/pto-tables/pto-tables';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { vi } from 'vitest';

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

  it('should configure default sort order for pending, approved, and historical tables', () => {
    const pendingStartDateCol = component.pendingColDef.find((x) => x.field === 'startDate');
    const approvedStartDateCol = component.approvedColDef.find((x) => x.field === 'startDate');
    const historicalDateCol = component.historicalColDef.find((x) => x.field === 'transactionDate');

    expect(pendingStartDateCol?.sort).toBe('asc');
    expect(approvedStartDateCol?.sort).toBe('asc');
    expect(historicalDateCol?.sort).toBe('desc');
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

  it('should open delete confirmation flow from approved table actions', () => {
    const request: PTORequest = {
      id: 99,
      employeeNumber: '12345',
      firstName: 'Test',
      lastName: 'User',
      email: 'test.user@atwell.com',
      supervisorNumber: '67890',
      supervisorFirstName: 'Supervisor',
      supervisorLastName: 'User',
      requestDate: 1735689600000,
      startDate: 1735776000000,
      endDate: 1735862400000,
      totalHours: 8,
      employeeNotes: 'note',
      isApproved: true,
      approvedBy: 'Manager User',
      approvedDate: 1735603200000,
      approvedNotes: 'Approved',
      isDeleted: false,
      deletedBy: null,
      deletedDate: null,
      deletedNotes: null,
    };
    vi.spyOn(component.store, 'getCurrentUserEmployeeNumber').mockReturnValue('12345');
    const requestDataSelectedSpy = vi.spyOn(component.requestDataSelected, 'emit');
    const managementActionSelectedSpy = vi.spyOn(component.managementActionSelected, 'emit');
    const managementFormVisibleSpy = vi.spyOn(component.managementFormVisible, 'emit');
    const actionsCol = component.approvedColDef.find((x) => x.headerName === 'Actions');
    const params = actionsCol?.cellRendererParams as {
      canDelete: (request: PTORequest) => boolean;
      onDelete: (request: PTORequest) => void;
    };

    expect(params.canDelete(request)).toBe(true);

    params.onDelete(request);

    expect(requestDataSelectedSpy).toHaveBeenCalledWith(request);
    expect(managementActionSelectedSpy).toHaveBeenCalledWith('delete');
    expect(managementFormVisibleSpy).toHaveBeenCalledWith(true);
  });

  it('should block delete confirmation flow from approved table actions for non-requesting users', () => {
    const request: PTORequest = {
      id: 100,
      employeeNumber: '54321',
      firstName: 'Other',
      lastName: 'User',
      email: 'other.user@atwell.com',
      supervisorNumber: '67890',
      supervisorFirstName: 'Supervisor',
      supervisorLastName: 'User',
      requestDate: 1735689600000,
      startDate: 1735776000000,
      endDate: 1735862400000,
      totalHours: 8,
      employeeNotes: 'note',
      isApproved: true,
      approvedBy: 'Manager User',
      approvedDate: 1735603200000,
      approvedNotes: 'Approved',
      isDeleted: false,
      deletedBy: null,
      deletedDate: null,
      deletedNotes: null,
    };
    vi.spyOn(component.store, 'getCurrentUserEmployeeNumber').mockReturnValue('12345');
    const requestDataSelectedSpy = vi.spyOn(component.requestDataSelected, 'emit');
    const managementActionSelectedSpy = vi.spyOn(component.managementActionSelected, 'emit');
    const managementFormVisibleSpy = vi.spyOn(component.managementFormVisible, 'emit');
    const actionsCol = component.approvedColDef.find((x) => x.headerName === 'Actions');
    const params = actionsCol?.cellRendererParams as {
      canDelete: (request: PTORequest) => boolean;
      onDelete: (request: PTORequest) => void;
    };

    expect(params.canDelete(request)).toBe(false);

    params.onDelete(request);

    expect(requestDataSelectedSpy).not.toHaveBeenCalled();
    expect(managementActionSelectedSpy).not.toHaveBeenCalled();
    expect(managementFormVisibleSpy).not.toHaveBeenCalled();
  });
});
