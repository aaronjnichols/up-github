import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { EmployeesService } from 'app/modules/pto/services/employees-service/employees-service';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { Store } from 'app/modules/pto/services/store';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';
import { vi } from 'vitest';

describe('Store', () => {
  let service: Store;
  let employeesServiceSpy: {
    employeeIsDirector: ReturnType<typeof vi.fn>;
    getDirectlySupervisedEmployees: ReturnType<typeof vi.fn>;
    getEmployeeByIdOrUsername: ReturnType<typeof vi.fn>;
    getEmployees: ReturnType<typeof vi.fn>;
    getPTODelegatesById: ReturnType<typeof vi.fn>;
    getPTODelegatesByIdForCalendar: ReturnType<typeof vi.fn>;
  };
  let requestsServiceSpy: {
    getApprovedUpcomingEmployeesRequests: ReturnType<typeof vi.fn>;
    getPTOHolidays: ReturnType<typeof vi.fn>;
    getPTOUsedYTDs: ReturnType<typeof vi.fn>;
    getPendingUpcomingEmployeesRequests: ReturnType<typeof vi.fn>;
  };
  let currentUserServiceSpy: {
    getUser: ReturnType<typeof vi.fn>;
  };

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

  const directReports: PTOEmployee[] = [
    {
      ...currentEmployee,
      employeeNumber: 'A',
      firstName: 'Direct',
      lastName: 'One',
    },
    {
      ...currentEmployee,
      employeeNumber: 'B',
      firstName: 'Direct',
      lastName: 'Two',
    },
  ];

  beforeEach(() => {
    employeesServiceSpy = {
      employeeIsDirector: vi.fn(),
      getDirectlySupervisedEmployees: vi.fn(),
      getEmployeeByIdOrUsername: vi.fn(),
      getEmployees: vi.fn(),
      getPTODelegatesById: vi.fn(),
      getPTODelegatesByIdForCalendar: vi.fn(),
    };
    requestsServiceSpy = {
      getApprovedUpcomingEmployeesRequests: vi.fn(),
      getPTOHolidays: vi.fn(),
      getPTOUsedYTDs: vi.fn(),
      getPendingUpcomingEmployeesRequests: vi.fn(),
    };
    currentUserServiceSpy = {
      getUser: vi.fn(),
    };

    currentUserServiceSpy.getUser.mockReturnValue(of({ name: 'AHI\\test.user', claims: [] }));
    employeesServiceSpy.getEmployeeByIdOrUsername.mockReturnValue(of(currentEmployee));
    employeesServiceSpy.employeeIsDirector.mockReturnValue(of(false));
    employeesServiceSpy.getDirectlySupervisedEmployees.mockReturnValue(of(directReports));
    employeesServiceSpy.getPTODelegatesById.mockReturnValue(of([]));
    employeesServiceSpy.getPTODelegatesByIdForCalendar.mockReturnValue(of([]));
    requestsServiceSpy.getPendingUpcomingEmployeesRequests.mockReturnValue(of([]));
    requestsServiceSpy.getApprovedUpcomingEmployeesRequests.mockReturnValue(of([]));
    requestsServiceSpy.getPTOUsedYTDs.mockReturnValue(of([]));
    requestsServiceSpy.getPTOHolidays.mockReturnValue(of([]));
    employeesServiceSpy.getEmployees.mockReturnValue(of([]));

    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        { provide: EmployeesService, useValue: employeesServiceSpy as unknown as EmployeesService },
        { provide: RequestsService, useValue: requestsServiceSpy as unknown as RequestsService },
        {
          provide: CurrentUserService,
          useValue: currentUserServiceSpy as unknown as CurrentUserService,
        },
      ],
    });
    service = TestBed.inject(Store);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should call direct reports once and set supervisor in loadCoreData', () => {
    service.loadCoreData();

    expect(employeesServiceSpy.getDirectlySupervisedEmployees).toHaveBeenCalledTimes(1);
    expect(service.isSupervisor()).toBe(true);
  });

  it('should call direct reports once and set supervisor in loadCalendarData', () => {
    service.loadCalendarData();

    expect(employeesServiceSpy.getDirectlySupervisedEmployees).toHaveBeenCalledTimes(1);
    expect(service.isSupervisor()).toBe(true);
  });
});
