import { inject, Injectable, signal } from '@angular/core';
import { EmployeesService } from 'app/modules/pto/services/employees-service/employees-service';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { normalizeUtcMidnightToLocalDate } from 'app/modules/pto/utils/date-utils';
import { PTOData } from 'app/modules/pto/viewmodels/pto-data';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { catchError, forkJoin, of } from 'rxjs';
import { PTOCalendarData } from '../viewmodels/pto-calendar-data';

@Injectable({
  providedIn: 'root',
})
export class Store {
  private readonly employeesService = inject(EmployeesService);
  private readonly requestsService = inject(RequestsService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  public username = signal<string>(''); //updates with impersonation
  public currentUserName = signal<string>('');
  public currentEmployee = signal<PTOEmployee>({
    employeeNumber: '',
    firstName: '',
    lastName: '',
    email: '',
    supervisorNumber: '',
    supervisorFirstName: '',
    supervisorLastName: '',
    status: '',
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
  });
  private currentUserEmployee = signal<PTOEmployee | null>(null); //current user - does not change with impersonation
  public isSupervisor = signal(false);
  public isAdmin = signal(false);
  public isDirector = signal(false);
  public employeeSummaries = signal<PTOEmployee[]>([]);
  public employees = signal<PTOEmployee[]>([]);
  public pendingRequests = signal<PTORequest[]>([]);
  public approvedRequests = signal<PTORequest[]>([]);
  public historicalRequests = signal<PTOHistory[]>([]);
  public holidays = signal<PTOHoliday[]>([]);

  private coreDataLoaded = signal<boolean>(false);
  private downstreamDataLoaded = signal<boolean>(false);
  private impCoreDataLoaded = signal<boolean>(false);
  private impDownstreamDataLoaded = signal<boolean>(false);
  private calendarDataLoaded = signal<boolean>(false);
  private impCalendarDataLoaded = signal<boolean>(false);
  private directorCalendarDataLoaded = signal<boolean>(false);
  private employeesLoaded = signal<boolean>(false);
  public loading = signal<boolean>(false);

  private coreData = signal<PTOData | null>(null);
  private coreDownstreamData = signal<PTOData | null>(null);
  private impCoreData = signal<PTOData | null>(null);
  private impDownstreamData = signal<PTOData | null>(null);
  private calendarData = signal<PTOCalendarData | null>(null);
  private impCalendarData = signal<PTOCalendarData | null>(null);
  private directorCalendarData = signal<PTOCalendarData | null>(null);
  private employeeSummaryRequestSequence = 0;

  loadCoreData() {
    this.telemetryContextService.setOperationContext('PTO.Data.LoadCore', 'pto');
    this.telemetryContextService.recordAction('submit', 'Loaded PTO Core Data');
    this.loading.set(true);
    if (this.coreDataLoaded()) {
      this.loadCurrentUser();
      const currentEmployee = this.currentEmployee();
      this.setEmployeeSummaryRowsByIds(
        this.mergeTeamEmployees([currentEmployee], this.coreData()!.ptoEmployees).map(
          (x) => x.employeeNumber,
        ),
        currentEmployee.employeeNumber ? currentEmployee : null,
      );
      this.pendingRequests.set(this.coreData()!.ptoPending);
      this.approvedRequests.set(this.coreData()!.ptoApproved);
      this.historicalRequests.set(this.coreData()!.ptoHistory);
    } else {
      this.withCurrentEmployee((emp) => {
        this.checkIfDirector();
        this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
          next: (emps) => {
            this.isSupervisor.set(emps.length > 1);
            this.employeesService.getPTODelegatesById(emp.employeeNumber).subscribe({
              next: (dg) => {
                const allEmps = this.mergeTeamEmployees(dg, emps);
                this.setEmployeeSummaryRowsByIds(
                  this.mergeTeamEmployees([emp], allEmps).map((x) => x.employeeNumber),
                  emp,
                );
                forkJoin({
                  pending: this.requestsService.getPendingUpcomingEmployeesRequests(
                    allEmps.map((x) => x.employeeNumber),
                  ),
                  approved: this.requestsService.getApprovedUpcomingEmployeesRequests(
                    allEmps.map((x) => x.employeeNumber),
                  ),
                  historical: this.requestsService.getPTOUsedYTDs(
                    allEmps.map((x) => x.employeeNumber),
                  ),
                }).subscribe({
                  next: (result) => {
                    this.pendingRequests.set(result.pending);
                    this.approvedRequests.set(result.approved);
                    this.historicalRequests.set(result.historical);
                    this.coreDataLoaded.set(true);

                    this.loadEmployeesToImpersonate();

                    this.coreData.set({
                      ptoEmployees: allEmps,
                      ptoPending: result.pending,
                      ptoApproved: result.approved,
                      ptoHistory: result.historical,
                    });
                  },
                });
              },
            });
          },
        });
      });
    }
    this.loading.set(false);
  }

  loadDownstreamData(employeeNumber: string, type: string) {
    this.telemetryContextService.setOperationContext('PTO.Data.LoadDownstream', 'pto');
    this.telemetryContextService.recordAction('submit', 'Loaded PTO Downstream Data');
    this.loading.set(true);
    if (type == 'self' && this.downstreamDataLoaded()) {
      this.loadCurrentUser();
      const currentEmployee = this.currentEmployee();
      this.setEmployeeSummaryRowsByIds(
        this.mergeTeamEmployees([currentEmployee], this.coreDownstreamData()!.ptoEmployees).map(
          (x) => x.employeeNumber,
        ),
        currentEmployee.employeeNumber ? currentEmployee : null,
      );
      this.pendingRequests.set(this.coreDownstreamData()!.ptoPending);
      this.approvedRequests.set(this.coreDownstreamData()!.ptoApproved);
      this.historicalRequests.set(this.coreDownstreamData()!.ptoHistory);
    } else if (type == 'impersonate' && this.impDownstreamDataLoaded()) {
      this.loadEmployeeById(employeeNumber);
      const currentEmployee = this.currentEmployee();
      this.setEmployeeSummaryRowsByIds(
        this.mergeTeamEmployees([currentEmployee], this.impDownstreamData()!.ptoEmployees).map(
          (x) => x.employeeNumber,
        ),
        currentEmployee.employeeNumber ? currentEmployee : null,
      );
      this.pendingRequests.set(this.impDownstreamData()!.ptoPending);
      this.approvedRequests.set(this.impDownstreamData()!.ptoApproved);
      this.historicalRequests.set(this.impDownstreamData()!.ptoHistory);
    } else {
      this.employeesService.getIndirectlySupervisedEmployees(employeeNumber).subscribe({
        next: (emps) => {
          this.employeesService.getPTODelegatesById(employeeNumber).subscribe({
            next: (dg) => {
              const allEmps = this.mergeTeamEmployees(dg, emps);
              this.setEmployeeSummaryRowsByIds(
                this.mergeTeamEmployees([this.currentEmployee()], allEmps).map(
                  (x) => x.employeeNumber,
                ),
                this.currentEmployee(),
              );
              forkJoin({
                pending: this.requestsService.getPendingUpcomingEmployeesRequests(
                  allEmps.map((x) => x.employeeNumber),
                ),
                approved: this.requestsService.getApprovedUpcomingEmployeesRequests(
                  allEmps.map((x) => x.employeeNumber),
                ),
                historical: this.requestsService.getPTOUsedYTDs(
                  allEmps.map((x) => x.employeeNumber),
                ),
                holidays: this.requestsService.getPTOHolidays(),
              }).subscribe({
                next: (result) => {
                  this.pendingRequests.set(result.pending);
                  this.approvedRequests.set(result.approved);
                  this.historicalRequests.set(result.historical);
                  this.holidays.set(result.holidays);

                  if (type == 'self') {
                    this.downstreamDataLoaded.set(true);
                    this.coreDownstreamData.set({
                      ptoEmployees: allEmps,
                      ptoPending: result.pending,
                      ptoApproved: result.approved,
                      ptoHistory: result.historical,
                    });
                  }

                  if (type == 'impersonate') {
                    this.impDownstreamDataLoaded.set(true);
                    this.impDownstreamData.set({
                      ptoEmployees: allEmps,
                      ptoPending: result.pending,
                      ptoApproved: result.approved,
                      ptoHistory: result.historical,
                    });
                  }
                },
              });
            },
          });
        },
      });
    }
    this.loading.set(false);
  }

  impersonateCoreData(newId: string) {
    this.telemetryContextService.setOperationContext('PTO.Data.LoadImpersonatedCore', 'pto');
    this.telemetryContextService.recordAction('submit', 'Loaded Impersonated PTO Core Data');
    this.loading.set(true);
    if (this.impCoreDataLoaded() && this.currentEmployee().employeeNumber === newId) {
      this.loadEmployeeById(newId);
      const currentEmployee = this.currentEmployee();
      this.setEmployeeSummaryRowsByIds(
        this.mergeTeamEmployees([currentEmployee], this.impCoreData()!.ptoEmployees).map(
          (x) => x.employeeNumber,
        ),
        currentEmployee.employeeNumber ? currentEmployee : null,
      );
      this.pendingRequests.set(this.impCoreData()!.ptoPending);
      this.approvedRequests.set(this.impCoreData()!.ptoApproved);
      this.historicalRequests.set(this.impCoreData()!.ptoHistory);
    } else {
      this.employeesService.getEmployeeByIdOrUsername(newId).subscribe({
        next: (emp) => {
          this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
          this.currentEmployee.set(emp);
          this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
            next: (emps) => {
              this.isSupervisor.set(emps.length > 1);
              this.employeesService.getPTODelegatesById(emp.employeeNumber).subscribe({
                next: (dg) => {
                  const allEmps = this.mergeTeamEmployees(dg, emps);
                  this.setEmployeeSummaryRowsByIds(
                    this.mergeTeamEmployees([emp], allEmps).map((x) => x.employeeNumber),
                    emp,
                  );
                  forkJoin({
                    pending: this.requestsService.getPendingUpcomingEmployeesRequests(
                      allEmps.map((x) => x.employeeNumber),
                    ),
                    approved: this.requestsService.getApprovedUpcomingEmployeesRequests(
                      allEmps.map((x) => x.employeeNumber),
                    ),
                    historical: this.requestsService.getPTOUsedYTDs(
                      allEmps.map((x) => x.employeeNumber),
                    ),
                    holidays: this.requestsService.getPTOHolidays(),
                  }).subscribe({
                    next: (result) => {
                      this.pendingRequests.set(result.pending);
                      this.approvedRequests.set(result.approved);
                      this.historicalRequests.set(result.historical);
                      this.holidays.set(result.holidays);
                      this.impCoreDataLoaded.set(true);

                      this.impCoreData.set({
                        ptoEmployees: allEmps,
                        ptoPending: result.pending,
                        ptoApproved: result.approved,
                        ptoHistory: result.historical,
                      });
                    },
                  });
                },
              });
            },
          });
        },
      });
    }
    this.loading.set(false);
  }

  loadCalendarData() {
    this.telemetryContextService.setOperationContext('PTO.Calendar.Load', 'pto');
    this.telemetryContextService.recordAction('submit', 'Loaded PTO Calendar Data');
    this.loading.set(true);
    if (this.calendarDataLoaded()) {
      this.loadCurrentUser();
      this.pendingRequests.set(this.calendarData()!.requests.filter((x) => !x.isApproved));
      this.approvedRequests.set(this.calendarData()!.requests.filter((x) => x.isApproved));
      this.historicalRequests.set(this.calendarData()!.histories);
      this.holidays.set(this.calendarData()!.holidays);
    } else {
      this.withCurrentEmployee((emp) => {
        this.checkIfDirector();
        this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
          next: (emps) => {
            this.isSupervisor.set(emps.length > 1);
            this.employeesService.getPTODelegatesByIdForCalendar(emp.employeeNumber).subscribe({
              next: (dg) => {
                const allEmps = this.mergeTeamEmployees(dg, emps);
                const calendarIds = [
                  ...new Set([emp.employeeNumber, ...allEmps.map((x) => x.employeeNumber)]),
                ];
                forkJoin({
                  pending: this.requestsService.getPendingUpcomingEmployeesRequests(
                    calendarIds,
                    'self',
                  ),
                  approved: this.requestsService.getApprovedUpcomingEmployeesRequests(
                    calendarIds,
                    'self',
                  ),
                  historical: this.requestsService.getPTOUsedYTDs(calendarIds, 'self'),
                  holidays: this.requestsService.getPTOHolidays(),
                }).subscribe({
                  next: (result) => {
                    const calendarData = this.buildCalendarDataWithTimezoneAdjustment(result);
                    this.calendarDataLoaded.set(true);
                    this.calendarData.set(calendarData);
                  },
                });
              },
            });
          },
        });
      });
    }
    this.loading.set(false);
  }

  loadTeamCalendarData(managerEmployeeNumber: string) {
    this.telemetryContextService.setOperationContext('PTO.Calendar.LoadTeam', 'pto');
    this.telemetryContextService.recordAction('submit', 'Loaded PTO Team Calendar Data');
    this.loading.set(true);
    void managerEmployeeNumber;
    if (this.impCalendarDataLoaded()) {
      this.pendingRequests.set(this.impCalendarData()!.requests.filter((x) => !x.isApproved));
      this.approvedRequests.set(this.impCalendarData()!.requests.filter((x) => x.isApproved));
      this.historicalRequests.set(this.impCalendarData()!.histories);
      this.holidays.set(this.impCalendarData()!.holidays);
    } else {
      this.employeesService.getDirectlySupervisedEmployees(managerEmployeeNumber).subscribe({
        next: (emps) => {
          this.employeesService.getPTODelegatesByIdForCalendar(managerEmployeeNumber).subscribe({
            next: (dg) => {
              const allEmps = this.mergeTeamEmployees(dg, emps);
              const employeeNumbers = allEmps.map((x) => x.employeeNumber);
              forkJoin({
                pending: this.requestsService.getPendingUpcomingEmployeesRequests(
                  employeeNumbers,
                  'team',
                ),
                approved: this.requestsService.getApprovedUpcomingEmployeesRequests(
                  employeeNumbers,
                  'team',
                ),
                historical: this.requestsService.getPTOUsedYTDs(employeeNumbers, 'team'),
                holidays: this.requestsService.getPTOHolidays(),
              }).subscribe({
                next: (result) => {
                  const calendarData = this.buildCalendarDataWithTimezoneAdjustment(result);
                  this.impCalendarDataLoaded.set(true);
                  this.impCalendarData.set(calendarData);
                },
              });
            },
          });
        },
      });
    }
    this.loading.set(false);
  }

  loadDownstreamDirectorData() {
    this.telemetryContextService.setOperationContext('PTO.Calendar.LoadDirectorDownstream', 'pto');
    this.telemetryContextService.recordAction('submit', 'Loaded PTO Director Downstream Calendar');
    this.loading.set(true);
    if (this.directorCalendarDataLoaded()) {
      this.loadCurrentUser();
      this.pendingRequests.set(this.directorCalendarData()!.requests.filter((x) => !x.isApproved));
      this.approvedRequests.set(this.directorCalendarData()!.requests.filter((x) => x.isApproved));
      this.historicalRequests.set(this.directorCalendarData()!.histories);
      this.holidays.set(this.directorCalendarData()!.holidays);
    } else {
      this.withCurrentEmployee((emp) => {
        this.employeesService.getEmployeesUnderSupervisor(emp.employeeNumber).subscribe({
          next: (indirectEmployees) => {
            this.employeesService.getPTODelegatesByIdForCalendar(emp.employeeNumber).subscribe({
              next: (dg) => {
                const allEmployees = this.mergeTeamEmployees(dg, indirectEmployees);
                forkJoin({
                  pending: this.requestsService.getPendingUpcomingEmployeesRequests(
                    allEmployees.map((x) => x.employeeNumber),
                    'director',
                  ),
                  approved: this.requestsService.getApprovedUpcomingEmployeesRequests(
                    allEmployees.map((x) => x.employeeNumber),
                    'director',
                  ),
                  historical: this.requestsService.getPTOUsedYTDs(
                    allEmployees.map((x) => x.employeeNumber),
                    'director',
                  ),
                  holidays: this.requestsService.getPTOHolidays(),
                }).subscribe({
                  next: (result) => {
                    const calendarData = this.buildCalendarDataWithTimezoneAdjustment(result);
                    this.directorCalendarDataLoaded.set(true);
                    this.directorCalendarData.set(calendarData);
                  },
                });
              },
            });
          },
        });
      });
    }
    this.loading.set(false);
  }

  loadEmployeesToImpersonate() {
    this.telemetryContextService.setOperationContext(
      'PTO.Employee.LoadImpersonationOptions',
      'pto',
    );
    this.telemetryContextService.recordAction(
      'submit',
      'Loaded PTO Employee Impersonation Options',
    );
    if (this.isAdmin()) {
      this.employeesService.getEmployees().subscribe({
        next: (emps) => {
          this.employees.set(emps);
          this.employeesLoaded.set(true);
        },
      });
    } else {
      this.employeesService
        .getDirectlySupervisedEmployees(
          this.currentUserEmployee()!.employeeNumber ?? this.currentEmployee().employeeNumber,
        )
        .subscribe({
          next: (emps) => {
            this.employeesService
              .getPTODelegatesById(
                this.currentUserEmployee()!.employeeNumber ?? this.currentEmployee().employeeNumber,
              )
              .subscribe({
                next: (dg) => {
                  const allEmps = this.mergeTeamEmployees(dg, emps);
                  this.employees.set(allEmps);
                  this.employeesLoaded.set(true);
                },
              });
          },
        });
    }
  }

  resetDataTracking() {
    this.telemetryContextService.recordAction('system', 'Reset PTO Data Tracking');
    this.coreDataLoaded.set(false);
    this.downstreamDataLoaded.set(false);
    this.impCoreDataLoaded.set(false);
    this.impDownstreamDataLoaded.set(false);
  }

  invalidateCache() {
    this.telemetryContextService.recordAction('system', 'Invalidated PTO Data Cache');
    this.coreDataLoaded.set(false);
    this.downstreamDataLoaded.set(false);
    this.impCoreDataLoaded.set(false);
    this.impDownstreamDataLoaded.set(false);
    this.calendarDataLoaded.set(false);
    this.impCalendarDataLoaded.set(false);
    this.directorCalendarDataLoaded.set(false);
    this.coreData.set(null);
    this.coreDownstreamData.set(null);
    this.impCoreData.set(null);
    this.impDownstreamData.set(null);
    this.calendarData.set(null);
    this.impCalendarData.set(null);
    this.directorCalendarData.set(null);
  }

  checkIfDirector() {
    this.employeesService.employeeIsDirector(this.currentEmployee().employeeNumber).subscribe({
      next: (result) => {
        this.isDirector.set(result);
      },
    });
  }

  addNewRequest(request: PTORequest) {
    this.telemetryContextService.recordAction('save', 'Created PTO Request');
    this.pendingRequests.update((x) => [...x, request]);
    this.invalidateCache();
  }

  updateRequest(request: PTORequest) {
    this.telemetryContextService.recordAction('save', 'Updated PTO Request');
    this.pendingRequests.update((x) =>
      x.map((y) => (y.id === request.id ? { ...y, ...request } : y)),
    );
    this.invalidateCache();
  }

  approveRequest(request: PTORequest) {
    this.telemetryContextService.recordAction('submit', 'Approved PTO Request');
    this.pendingRequests.update((x) => x.filter((y) => y.id !== request.id));
    this.approvedRequests.update((x) => [...x, request]);
    this.invalidateCache();
  }

  removeRequest(id: number) {
    this.telemetryContextService.recordAction('submit', 'Removed PTO Request');
    this.pendingRequests.update((x) => x.filter((y) => y.id !== id));
    this.approvedRequests.update((x) => x.filter((y) => y.id !== id));
    this.invalidateCache();
  }

  private withCurrentEmployee(onEmployee: (employee: PTOEmployee) => void): void {
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        this.username.set(user.name);
        this.isAdmin.set(user.claims.includes('PTO_ADMIN'));
        const cachedCurrentUserEmployee = this.currentUserEmployee();
        if (cachedCurrentUserEmployee) {
          this.currentUserName.set(
            cachedCurrentUserEmployee.firstName + ' ' + cachedCurrentUserEmployee.lastName,
          );
          this.currentEmployee.set(cachedCurrentUserEmployee);
          onEmployee(cachedCurrentUserEmployee);
          return;
        }
        this.employeesService.getEmployeeByIdOrUsername(this.username()).subscribe({
          next: (emp) => {
            this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
            this.currentEmployee.set(emp);
            this.currentUserEmployee.set(emp);
            onEmployee(emp);
          },
        });
      },
    });
  }

  private loadCurrentUser(): void {
    const cachedCurrentUserEmployee = this.currentUserEmployee();
    if (cachedCurrentUserEmployee) {
      this.currentUserName.set(
        cachedCurrentUserEmployee.firstName + ' ' + cachedCurrentUserEmployee.lastName,
      );
      this.currentEmployee.set(cachedCurrentUserEmployee);
      return;
    }

    this.currentUserService.getUser().subscribe({
      next: (user) => {
        this.employeesService.getEmployeeByIdOrUsername(user.name).subscribe({
          next: (emp) => {
            this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
            this.currentEmployee.set(emp);
            this.currentUserEmployee.set(emp);
          },
        });
      },
    });
  }

  private loadEmployeeById(id: string): void {
    this.employeesService.getEmployeeByIdOrUsername(id).subscribe({
      next: (emp) => {
        this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
        this.currentEmployee.set(emp);
      },
    });
  }

  getCurrentUserEmployeeNumber(): string {
    return this.currentUserEmployee()?.employeeNumber ?? '';
  }

  private mergeTeamEmployees(...groups: PTOEmployee[][]): PTOEmployee[] {
    const employeesById = new Map<string, PTOEmployee>();
    for (const group of groups) {
      for (const employee of group) {
        if (!employeesById.has(employee.employeeNumber)) {
          employeesById.set(employee.employeeNumber, employee);
        }
      }
    }
    return [...employeesById.values()];
  }

  private setEmployeeSummaryRowsByIds(
    employeeNumbers: string[],
    fallbackEmployee: PTOEmployee | null = null,
  ): void {
    const requestSequence = ++this.employeeSummaryRequestSequence;
    const uniqueNumbers = [...new Set(employeeNumbers.filter((x) => x?.trim().length > 0))];
    if (uniqueNumbers.length === 0) {
      if (fallbackEmployee) {
        this.employeeSummaries.set([fallbackEmployee]);
      }
      return;
    }

    forkJoin(
      uniqueNumbers.map((employeeNumber) =>
        this.employeesService
          .getEmployeeByIdOrUsername(employeeNumber)
          .pipe(catchError(() => of(null))),
      ),
    ).subscribe({
      next: (employees) => {
        if (requestSequence !== this.employeeSummaryRequestSequence) {
          return;
        }
        const resolvedEmployees = employees.filter((x): x is PTOEmployee => x !== null);
        const mergedEmployees = fallbackEmployee
          ? this.mergeTeamEmployees([fallbackEmployee], resolvedEmployees)
          : this.mergeTeamEmployees(resolvedEmployees);
        this.employeeSummaries.set(this.sortEmployeeSummaries(mergedEmployees));
      },
    });
  }

  private sortEmployeeSummaries(employees: PTOEmployee[]): PTOEmployee[] {
    return [...employees].sort(
      (x, y) =>
        x.lastName.localeCompare(y.lastName, undefined, { sensitivity: 'base' }) ||
        x.firstName.localeCompare(y.firstName, undefined, { sensitivity: 'base' }),
    );
  }

  private buildCalendarDataWithTimezoneAdjustment(result: {
    pending: PTORequest[];
    approved: PTORequest[];
    historical: PTOHistory[];
    holidays: PTOHoliday[];
  }): PTOCalendarData {
    const adjustedHistories = this.adjustHistoryDatesForTimezone(result.historical);
    const adjustedHolidays = this.adjustHolidayDatesForTimezone(result.holidays);
    this.pendingRequests.set(result.pending);
    this.approvedRequests.set(result.approved);
    this.historicalRequests.set(adjustedHistories);
    this.holidays.set(adjustedHolidays);
    return {
      requests: result.pending.concat(result.approved),
      histories: adjustedHistories,
      holidays: adjustedHolidays,
    };
  }

  private adjustHistoryDatesForTimezone(histories: PTOHistory[]): PTOHistory[] {
    return histories.map((h) => ({
      ...h,
      transactionDate: normalizeUtcMidnightToLocalDate(h.transactionDate),
    }));
  }

  private adjustHolidayDatesForTimezone(holidays: PTOHoliday[]): PTOHoliday[] {
    return holidays.map((h) => ({
      ...h,
      date: normalizeUtcMidnightToLocalDate(h.date),
    }));
  }
}
