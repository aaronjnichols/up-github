import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { EmployeesService } from 'app/modules/pto/services/employees-service/employees-service';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { Store } from 'app/modules/pto/services/store';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of, Subject } from 'rxjs';
import { vi } from 'vitest';

describe('Store', () => {
  let service: Store;
  let employeesServiceSpy: {
    employeeIsDirector: ReturnType<typeof vi.fn>;
    getDirectlySupervisedEmployees: ReturnType<typeof vi.fn>;
    getEmployeeByIdOrUsername: ReturnType<typeof vi.fn>;
    getEmployees: ReturnType<typeof vi.fn>;
    getEmployeesUnderSupervisor: ReturnType<typeof vi.fn>;
    getIndirectlySupervisedEmployees: ReturnType<typeof vi.fn>;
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
  const indirectReports: PTOEmployee[] = [
    {
      ...currentEmployee,
      employeeNumber: 'C',
      firstName: 'Indirect',
      lastName: 'One',
    },
    {
      ...currentEmployee,
      employeeNumber: 'D',
      firstName: 'Indirect',
      lastName: 'Two',
    },
  ];

  const getEmployeeById = (id: string): PTOEmployee => {
    if (id === 'AHI\\test.user' || id === currentEmployee.employeeNumber) {
      return currentEmployee;
    }
    return {
      ...currentEmployee,
      employeeNumber: id,
      firstName: `Emp${id}`,
      lastName: 'User',
      email: `emp${id.toLowerCase()}@atwell.com`,
    };
  };

  beforeEach(() => {
    employeesServiceSpy = {
      employeeIsDirector: vi.fn(),
      getDirectlySupervisedEmployees: vi.fn(),
      getEmployeeByIdOrUsername: vi.fn(),
      getEmployees: vi.fn(),
      getEmployeesUnderSupervisor: vi.fn(),
      getIndirectlySupervisedEmployees: vi.fn(),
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
    employeesServiceSpy.getEmployeeByIdOrUsername.mockImplementation((id: string) =>
      of(getEmployeeById(id)),
    );
    employeesServiceSpy.employeeIsDirector.mockReturnValue(of(false));
    employeesServiceSpy.getDirectlySupervisedEmployees.mockReturnValue(of(directReports));
    employeesServiceSpy.getEmployeesUnderSupervisor.mockReturnValue(of(indirectReports));
    employeesServiceSpy.getIndirectlySupervisedEmployees.mockReturnValue(of(indirectReports));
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

  it('should call direct reports twice and set supervisor in loadCoreData', () => {
    service.loadCoreData();

    expect(employeesServiceSpy.getDirectlySupervisedEmployees).toHaveBeenCalledTimes(2);
    expect(employeesServiceSpy.getDirectlySupervisedEmployees).toHaveBeenCalledWith('123');
    expect(service.isSupervisor()).toBe(true);
  });

  it('should keep employee summary from employee payload while deduplicating team ids', () => {
    const delegateLikeEmployees: PTOEmployee[] = [
      {
        ...currentEmployee,
        employeeNumber: 'A',
        firstName: 'Delegate',
        lastName: 'Duplicate',
      },
      {
        ...currentEmployee,
        employeeNumber: 'E',
        firstName: 'Associated',
        lastName: 'Employee',
      },
    ];
    employeesServiceSpy.getPTODelegatesById.mockReturnValue(of(delegateLikeEmployees));

    service.loadCoreData();

    const requestedIds = requestsServiceSpy.getPendingUpcomingEmployeesRequests.mock
      .calls[0][0] as string[];
    const summaryIds = service.employeeSummaries().map((x) => x.employeeNumber);

    expect([...requestedIds].sort()).toEqual(['A', 'B', 'E']);
    expect([...summaryIds].sort()).toEqual(['123', 'A', 'B', 'E']);
  });

  it('should use two-level downstream employees for index downstream data loading', () => {
    service.loadDownstreamData('123', 'self');

    expect(employeesServiceSpy.getIndirectlySupervisedEmployees).toHaveBeenCalledWith('123');
    expect(employeesServiceSpy.getEmployeesUnderSupervisor).not.toHaveBeenCalled();
    expect(requestsServiceSpy.getPendingUpcomingEmployeesRequests).toHaveBeenCalledWith(['C', 'D']);
    expect(requestsServiceSpy.getApprovedUpcomingEmployeesRequests).toHaveBeenCalledWith([
      'C',
      'D',
    ]);
    expect(requestsServiceSpy.getPTOUsedYTDs).toHaveBeenCalledWith(['C', 'D']);
  });

  it('should set summary row from impersonated employee payload', () => {
    const impersonatedEmployee: PTOEmployee = {
      ...currentEmployee,
      employeeNumber: '777',
      firstName: 'Impersonated',
      lastName: 'Employee',
      utilizationTarget: 0.7,
      utilizationActual: 0.65,
      utilizationDelta: -0.05,
    };
    employeesServiceSpy.getEmployeeByIdOrUsername.mockReturnValue(of(impersonatedEmployee));

    service.impersonateCoreData('777');

    expect(service.employeeSummaries()).toEqual([impersonatedEmployee]);
  });

  it('should include delegates and associates in impersonated summary rows', () => {
    const impersonatedEmployee: PTOEmployee = {
      ...currentEmployee,
      employeeNumber: '777',
      firstName: 'Impersonated',
      lastName: 'Employee',
    };
    const impersonatedDirect: PTOEmployee[] = [{ ...currentEmployee, employeeNumber: 'I1' }];
    const impersonatedDelegates: PTOEmployee[] = [{ ...currentEmployee, employeeNumber: 'I2' }];

    employeesServiceSpy.getEmployeeByIdOrUsername.mockImplementation((id: string) =>
      of(id === '777' ? impersonatedEmployee : getEmployeeById(id)),
    );
    employeesServiceSpy.getDirectlySupervisedEmployees.mockImplementation((id: string) =>
      of(id === '777' ? impersonatedDirect : directReports),
    );
    employeesServiceSpy.getPTODelegatesById.mockImplementation((id: string) =>
      of(id === '777' ? impersonatedDelegates : []),
    );

    service.impersonateCoreData('777');

    const summaryIds = service.employeeSummaries().map((x) => x.employeeNumber);
    expect([...summaryIds].sort()).toEqual(['777', 'I1', 'I2']);
  });

  it('should order summary rows by ascending last name', () => {
    const employeeById: Record<string, PTOEmployee> = {
      '123': { ...currentEmployee, employeeNumber: '123', firstName: 'Core', lastName: 'User' },
      A: { ...currentEmployee, employeeNumber: 'A', firstName: 'Ann', lastName: 'Anderson' },
      B: { ...currentEmployee, employeeNumber: 'B', firstName: 'Mia', lastName: 'Miller' },
      E: { ...currentEmployee, employeeNumber: 'E', firstName: 'Zoe', lastName: 'Zulu' },
    };
    const directTeam = [employeeById['A'], employeeById['B']];
    const delegateTeam = [employeeById['E']];

    employeesServiceSpy.getEmployeeByIdOrUsername.mockImplementation((id: string) =>
      of(employeeById[id] ?? getEmployeeById(id)),
    );
    employeesServiceSpy.getDirectlySupervisedEmployees.mockReturnValue(of(directTeam));
    employeesServiceSpy.getPTODelegatesById.mockReturnValue(of(delegateTeam));

    service.loadCoreData();

    expect(service.employeeSummaries().map((x) => x.employeeNumber)).toEqual([
      'A',
      'B',
      '123',
      'E',
    ]);
  });

  it('should refresh impersonated dataset when switching to a different employee', () => {
    const firstEmployee: PTOEmployee = {
      ...currentEmployee,
      employeeNumber: '111',
      firstName: 'First',
      lastName: 'User',
    };
    const secondEmployee: PTOEmployee = {
      ...currentEmployee,
      employeeNumber: '222',
      firstName: 'Second',
      lastName: 'User',
    };
    const firstTeam: PTOEmployee[] = [{ ...currentEmployee, employeeNumber: 'A1' }];
    const secondTeam: PTOEmployee[] = [{ ...currentEmployee, employeeNumber: 'B1' }];
    const firstPending: PTORequest[] = [
      {
        id: 11,
        employeeNumber: 'A1',
        firstName: 'First',
        lastName: 'Pending',
        email: 'first.pending@atwell.com',
        supervisorNumber: '999',
        supervisorFirstName: 'Supervisor',
        supervisorLastName: 'User',
        requestDate: 1735689600000,
        startDate: 1735776000000,
        endDate: 1735862400000,
        totalHours: 8,
        employeeNotes: null,
        isApproved: false,
        approvedBy: null,
        approvedDate: null,
        approvedNotes: null,
        isDeleted: false,
        deletedBy: null,
        deletedDate: null,
        deletedNotes: null,
      },
    ];
    const secondPending: PTORequest[] = [
      {
        id: 22,
        employeeNumber: 'B1',
        firstName: 'Second',
        lastName: 'Pending',
        email: 'second.pending@atwell.com',
        supervisorNumber: '999',
        supervisorFirstName: 'Supervisor',
        supervisorLastName: 'User',
        requestDate: 1735689600000,
        startDate: 1735776000000,
        endDate: 1735862400000,
        totalHours: 16,
        employeeNotes: null,
        isApproved: false,
        approvedBy: null,
        approvedDate: null,
        approvedNotes: null,
        isDeleted: false,
        deletedBy: null,
        deletedDate: null,
        deletedNotes: null,
      },
    ];

    employeesServiceSpy.getEmployeeByIdOrUsername.mockImplementation((id: string) =>
      of(id === '111' ? firstEmployee : secondEmployee),
    );
    employeesServiceSpy.getDirectlySupervisedEmployees.mockImplementation((id: string) =>
      of(id === '111' ? firstTeam : secondTeam),
    );
    requestsServiceSpy.getPendingUpcomingEmployeesRequests.mockImplementation((ids: string[]) =>
      of(ids.includes('A1') ? firstPending : secondPending),
    );
    requestsServiceSpy.getApprovedUpcomingEmployeesRequests.mockReturnValue(of([]));
    requestsServiceSpy.getPTOUsedYTDs.mockReturnValue(of([]));

    service.impersonateCoreData('111');
    expect(service.pendingRequests()).toEqual(firstPending);

    service.impersonateCoreData('222');

    expect(service.employeeSummaries()).toEqual([secondEmployee]);
    expect(service.pendingRequests()).toEqual(secondPending);
  });

  it('should keep current employee in summary rows when loading cached core data', () => {
    service.loadCoreData();

    service.loadCoreData();

    expect(service.employeeSummaries().map((x) => x.employeeNumber)).toEqual(['A', 'B', '123']);
  });

  it('should not refetch current user identity when loading cached core data', () => {
    service.loadCoreData();
    employeesServiceSpy.getEmployeeByIdOrUsername.mockClear();

    service.loadCoreData();

    expect(employeesServiceSpy.getEmployeeByIdOrUsername).not.toHaveBeenCalledWith(
      'AHI\\test.user',
    );
  });

  it('should ignore stale summary responses when a newer summary request finishes first', () => {
    const firstSummaryEmployee = new Subject<PTOEmployee>();
    const secondSummaryEmployee = new Subject<PTOEmployee>();
    employeesServiceSpy.getEmployeeByIdOrUsername.mockImplementation((id: string) => {
      if (id === 'A') {
        return firstSummaryEmployee.asObservable();
      }
      if (id === 'B') {
        return secondSummaryEmployee.asObservable();
      }
      return of(getEmployeeById(id));
    });
    const storeWithPrivateMethod = service as unknown as {
      setEmployeeSummaryRowsByIds: (
        employeeNumbers: string[],
        fallbackEmployee?: PTOEmployee | null,
      ) => void;
    };

    storeWithPrivateMethod.setEmployeeSummaryRowsByIds(['A']);
    storeWithPrivateMethod.setEmployeeSummaryRowsByIds(['B']);

    secondSummaryEmployee.next({
      ...currentEmployee,
      employeeNumber: 'B',
      firstName: 'Second',
      lastName: 'User',
    });
    secondSummaryEmployee.complete();
    expect(service.employeeSummaries().map((x) => x.employeeNumber)).toEqual(['B']);

    firstSummaryEmployee.next({
      ...currentEmployee,
      employeeNumber: 'A',
      firstName: 'First',
      lastName: 'User',
    });
    firstSummaryEmployee.complete();

    expect(service.employeeSummaries().map((x) => x.employeeNumber)).toEqual(['B']);
  });

  it('should call direct reports once and set supervisor in loadCalendarData', () => {
    service.loadCalendarData();

    expect(employeesServiceSpy.getDirectlySupervisedEmployees).toHaveBeenCalledTimes(1);
    expect(employeesServiceSpy.getPTODelegatesByIdForCalendar).toHaveBeenCalledWith('123');
    expect(requestsServiceSpy.getPendingUpcomingEmployeesRequests).toHaveBeenCalledWith(
      ['123', 'A', 'B'],
      'self',
    );
    expect(requestsServiceSpy.getApprovedUpcomingEmployeesRequests).toHaveBeenCalledWith(
      ['123', 'A', 'B'],
      'self',
    );
    expect(requestsServiceSpy.getPTOUsedYTDs).toHaveBeenCalledWith(['123', 'A', 'B'], 'self');
    expect(service.isSupervisor()).toBe(true);
  });

  it('should not refetch current employee when loading cached calendar data', () => {
    service.loadCalendarData();
    employeesServiceSpy.getEmployeeByIdOrUsername.mockClear();

    service.loadCalendarData();

    expect(employeesServiceSpy.getEmployeeByIdOrUsername).not.toHaveBeenCalled();
  });

  it('should not refetch current employee when loading calendar after core data', () => {
    service.loadCoreData();
    employeesServiceSpy.getEmployeeByIdOrUsername.mockClear();

    service.loadCalendarData();

    expect(employeesServiceSpy.getEmployeeByIdOrUsername).not.toHaveBeenCalled();
  });

  it('should load team calendar data from direct supervisees of manager', () => {
    service.loadTeamCalendarData('999');

    expect(employeesServiceSpy.getDirectlySupervisedEmployees).toHaveBeenCalledWith('999');
    expect(requestsServiceSpy.getPendingUpcomingEmployeesRequests).toHaveBeenCalledWith(
      ['A', 'B'],
      'team',
    );
    expect(requestsServiceSpy.getApprovedUpcomingEmployeesRequests).toHaveBeenCalledWith(
      ['A', 'B'],
      'team',
    );
    expect(requestsServiceSpy.getPTOUsedYTDs).toHaveBeenCalledWith(['A', 'B'], 'team');
    expect(employeesServiceSpy.getEmployeesUnderSupervisor).not.toHaveBeenCalled();
    expect(employeesServiceSpy.getPTODelegatesById).not.toHaveBeenCalled();
  });

  it('should load director downstream calendar data from indirect supervisees of current user', () => {
    service.loadDownstreamDirectorData();

    expect(employeesServiceSpy.getEmployeesUnderSupervisor).toHaveBeenCalledWith('123');
    expect(employeesServiceSpy.getDirectlySupervisedEmployees).not.toHaveBeenCalled();
    expect(employeesServiceSpy.getPTODelegatesByIdForCalendar).toHaveBeenCalledWith('123');
    expect(requestsServiceSpy.getPendingUpcomingEmployeesRequests).toHaveBeenCalledWith(
      ['C', 'D'],
      'director',
    );
    expect(requestsServiceSpy.getApprovedUpcomingEmployeesRequests).toHaveBeenCalledWith(
      ['C', 'D'],
      'director',
    );
    expect(requestsServiceSpy.getPTOUsedYTDs).toHaveBeenCalledWith(['C', 'D'], 'director');
  });

  it('should keep timezone-adjusted date values consistent between core and team calendar data', () => {
    const history: PTOHistory = {
      id: '1',
      employeeNumber: 'A',
      firstName: 'Direct',
      lastName: 'One',
      email: 'direct.one@atwell.com',
      ptoStandard: 8,
      ptoOther: 0,
      transactionDate: 1735689600000,
      timesheetComment: 'Test',
    };
    const holiday: PTOHoliday = {
      id: '1',
      name: 'Holiday',
      date: 1735689600000,
      notes: '',
    };
    requestsServiceSpy.getPTOUsedYTDs.mockReturnValue(of([history]));
    requestsServiceSpy.getPTOHolidays.mockReturnValue(of([holiday]));

    service.loadCalendarData();
    const coreHistoryDate = service.historicalRequests()[0]?.transactionDate;
    const coreHolidayDate = service.holidays()[0]?.date;

    service.loadTeamCalendarData('999');
    const teamHistoryDate = service.historicalRequests()[0]?.transactionDate;
    const teamHolidayDate = service.holidays()[0]?.date;

    expect(teamHistoryDate).toBe(coreHistoryDate);
    expect(teamHolidayDate).toBe(coreHolidayDate);
  });

  it('should remove matching request id from both pending and approved collections', () => {
    const pendingRequest: PTORequest = {
      id: 1,
      employeeNumber: '123',
      firstName: 'Pending',
      lastName: 'User',
      email: 'pending.user@atwell.com',
      supervisorNumber: '999',
      supervisorFirstName: 'Supervisor',
      supervisorLastName: 'User',
      requestDate: 1735689600000,
      startDate: 1735776000000,
      endDate: 1735862400000,
      totalHours: 8,
      employeeNotes: null,
      isApproved: false,
      approvedBy: null,
      approvedDate: null,
      approvedNotes: null,
      isDeleted: false,
      deletedBy: null,
      deletedDate: null,
      deletedNotes: null,
    };
    const approvedRequest: PTORequest = {
      ...pendingRequest,
      id: 2,
      firstName: 'Approved',
      isApproved: true,
      approvedBy: 'Manager User',
      approvedDate: 1735603200000,
      approvedNotes: 'Approved',
    };
    service.pendingRequests.set([pendingRequest]);
    service.approvedRequests.set([approvedRequest]);

    service.removeRequest(2);

    expect(service.pendingRequests()).toEqual([pendingRequest]);
    expect(service.approvedRequests()).toEqual([]);
  });
});
