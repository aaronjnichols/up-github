import { inject, Injectable, signal } from '@angular/core';
import { EmployeesService } from 'app/modules/pto/services/employees-service/employees-service';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { PTOData } from 'app/modules/pto/viewmodels/pto-data';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { forkJoin } from 'rxjs';
import { PTOCalendarData } from '../viewmodels/pto-calendar-data';

@Injectable({
  providedIn: 'root',
})
export class Store {
  private readonly employeesService = inject(EmployeesService);
  private readonly requestsService = inject(RequestsService);
  private readonly currentUserService = inject(CurrentUserService);

  public username = signal<string>('');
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
    office: '',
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
  public isSupervisor = signal(false);
  public isAdmin = signal(false);
  public isDirector = signal(false);
  public employeeSummaries = signal<PTOEmployee[]>([]);
  public employees = signal<PTOEmployee[]>([]);
  private delegates = signal<PTOEmployee[]>([]);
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

  loadCoreData() {
    this.loading.set(true);
    if (this.coreDataLoaded()) {
      this.loadCurrentUser();
      this.employeeSummaries.set(this.coreData()!.ptoEmployees);
      this.pendingRequests.set(this.coreData()!.ptoPending);
      this.approvedRequests.set(this.coreData()!.ptoApproved);
      this.historicalRequests.set(this.coreData()!.ptoHistory);
    } else {
      this.currentUserService.getUser().subscribe({
        next: (employee) => {
          this.username.set(employee.name);
          this.isAdmin.set(employee.claims.includes('PTO_ADMIN'));
          this.employeesService.getEmployeeByIdOrUsername(this.username()).subscribe({
            next: (emp) => {
              this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
              this.currentEmployee.set(emp);
              this.checkIfDirector();
              this.checkIfSupervisor();
              this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
                next: (emps) => {
                  this.employeesService.getPTODelegatesById(emp.employeeNumber).subscribe({
                    next: (dg) => {
                      const allEmps = dg.concat(emps);
                      this.delegates.set(allEmps);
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
                          const updatedEmps = this.sumScheduledPTO(allEmps, result.approved);
                          this.employeeSummaries.set(updatedEmps);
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
            },
          });
        },
      });
    }
    this.loading.set(false);
  }

  loadDownstreamData(employeeNumber: string, type: string) {
    this.loading.set(true);
    if (type == 'self' && this.downstreamDataLoaded()) {
      this.loadCurrentUser();
      this.employeeSummaries.set(this.coreDownstreamData()!.ptoEmployees);
      this.pendingRequests.set(this.coreDownstreamData()!.ptoPending);
      this.approvedRequests.set(this.coreDownstreamData()!.ptoApproved);
      this.historicalRequests.set(this.coreDownstreamData()!.ptoHistory);
    } else if (type == 'impersonate' && this.impDownstreamDataLoaded()) {
      this.loadEmployeeById(employeeNumber);
      this.employeeSummaries.set(this.impDownstreamData()!.ptoEmployees);
      this.pendingRequests.set(this.impDownstreamData()!.ptoPending);
      this.approvedRequests.set(this.impDownstreamData()!.ptoApproved);
      this.historicalRequests.set(this.impDownstreamData()!.ptoHistory);
    } else {
      this.employeesService.getEmployeesUnderSupervisor(employeeNumber).subscribe({
        next: (emps) => {
          this.employeesService.getPTODelegatesById(employeeNumber).subscribe({
            next: (dg) => {
              const allEmps = dg.concat(emps);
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
                  const updatedEmps = this.sumScheduledPTO(allEmps, result.approved);
                  this.employeeSummaries.set(updatedEmps);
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
    this.loading.set(true);
    if (this.impCoreDataLoaded()) {
      this.loadEmployeeById(newId);
      this.employeeSummaries.set(this.impCoreData()!.ptoEmployees);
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
              this.employeesService.getPTODelegatesById(emp.employeeNumber).subscribe({
                next: (dg) => {
                  const allEmps = dg.concat(emps);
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
                      const updatedEmps = this.sumScheduledPTO(allEmps, result.approved);
                      this.employeeSummaries.set(updatedEmps);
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
    this.loading.set(true);
    if (this.calendarDataLoaded()) {
      this.loadCurrentUser();
      this.pendingRequests.set(this.calendarData()!.requests.filter((x) => !x.isApproved));
      this.approvedRequests.set(this.calendarData()!.requests.filter((x) => x.isApproved));
      this.historicalRequests.set(this.calendarData()!.histories);
    } else {
      this.currentUserService.getUser().subscribe({
        next: (employee) => {
          this.username.set(employee.name);
          this.isAdmin.set(employee.claims.includes('PTO_ADMIN'));
          this.employeesService.getEmployeeByIdOrUsername(this.username()).subscribe({
            next: (emp) => {
              this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
              this.currentEmployee.set(emp);
              this.checkIfDirector();
              this.checkIfSupervisor();
              this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
                next: (emps) => {
                  this.employeesService
                    .getPTODelegatesByIdForCalendar(emp.employeeNumber)
                    .subscribe({
                      next: (dg) => {
                        const allEmps = dg.concat(emps);
                        this.delegates.set(allEmps);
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
                            const adjustedHistories = this.adjustHistoryDatesForTimezone(
                              result.historical,
                            );
                            const adjustedHolidays = this.adjustHolidayDatesForTimezone(
                              result.holidays,
                            );
                            this.pendingRequests.set(result.pending);
                            this.approvedRequests.set(result.approved);
                            this.historicalRequests.set(adjustedHistories);
                            this.holidays.set(adjustedHolidays);
                            this.calendarDataLoaded.set(true);

                            this.calendarData.set({
                              requests: result.pending.concat(result.approved),
                              histories: adjustedHistories,
                              holidays: adjustedHolidays,
                            });
                          },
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

  impersonateCalendarData(newId: string) {
    this.loading.set(true);
    if (this.impCalendarDataLoaded()) {
      this.loadEmployeeById(newId);
      this.pendingRequests.set(this.impCalendarData()!.requests.filter((x) => !x.isApproved));
      this.approvedRequests.set(this.impCalendarData()!.requests.filter((x) => x.isApproved));
      this.historicalRequests.set(this.impCalendarData()!.histories);
    } else {
      this.employeesService.getEmployeeByIdOrUsername(newId).subscribe({
        next: (emp) => {
          this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
          this.currentEmployee.set(emp);
          this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
            next: (emps) => {
              this.employeesService.getPTODelegatesById(emp.employeeNumber).subscribe({
                next: (dg) => {
                  const allEmps = dg.concat(emps);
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
                      const adjustedHistories = this.adjustHistoryDatesForTimezone(
                        result.historical,
                      );
                      const adjustedHolidays = this.adjustHolidayDatesForTimezone(result.holidays);
                      this.pendingRequests.set(result.pending);
                      this.approvedRequests.set(result.approved);
                      this.historicalRequests.set(adjustedHistories);
                      this.holidays.set(adjustedHolidays);
                      this.impCalendarDataLoaded.set(true);

                      this.impCalendarData.set({
                        requests: result.pending.concat(result.approved),
                        histories: adjustedHistories,
                        holidays: adjustedHolidays,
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

  loadDownstreamDirectorData() {
    this.loading.set(true);
    if (this.directorCalendarDataLoaded()) {
      this.loadCurrentUser();
      this.pendingRequests.set(this.directorCalendarData()!.requests.filter((x) => !x.isApproved));
      this.approvedRequests.set(this.directorCalendarData()!.requests.filter((x) => x.isApproved));
      this.historicalRequests.set(this.directorCalendarData()!.histories);
    } else {
      this.currentUserService.getUser().subscribe({
        next: (employee) => {
          this.username.set(employee.name);
          this.isAdmin.set(employee.claims.includes('PTO_ADMIN'));
          this.employeesService.getEmployeeByIdOrUsername(this.username()).subscribe({
            next: (emp) => {
              this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
              this.currentEmployee.set(emp);
              this.checkIfDirector();
              this.checkIfSupervisor();
              this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
                next: (emps) => {
                  this.employeesService
                    .getPTODelegatesByIdForCalendar(emp.employeeNumber)
                    .subscribe({
                      next: (dg) => {
                        const allEmps = dg.concat(emps);
                        this.delegates.set(allEmps);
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
                            const adjustedHistories = this.adjustHistoryDatesForTimezone(
                              result.historical,
                            );
                            const adjustedHolidays = this.adjustHolidayDatesForTimezone(
                              result.holidays,
                            );
                            this.pendingRequests.set(result.pending);
                            this.approvedRequests.set(result.approved);
                            this.historicalRequests.set(adjustedHistories);
                            this.holidays.set(adjustedHolidays);
                            this.directorCalendarDataLoaded.set(true);

                            this.directorCalendarData.set({
                              requests: result.pending.concat(result.approved),
                              histories: adjustedHistories,
                              holidays: adjustedHolidays,
                            });
                          },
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

  loadEmployeesToImpersonate() {
    if (this.isAdmin()) {
      this.employeesService.getEmployees().subscribe({
        next: (emps) => {
          this.employees.set(emps);
          this.employeesLoaded.set(true);
        },
      });
    } else {
      this.employees.set(this.delegates());
      this.employeesLoaded.set(true);
    }
  }

  sumScheduledPTO(base: PTOEmployee[], updates: PTORequest[]): PTOEmployee[] {
    const sums: Record<string, number> = updates.reduce(
      (x, y) => {
        x[y.employeeNumber] = (x[y.employeeNumber] ?? 0) + y.totalHours;
        return x;
      },
      {} as Record<string, number>,
    );

    return base.map((item) =>
      sums[item.employeeNumber] !== undefined
        ? { ...item, ptoScheduled: item.ptoScheduled + sums[item.employeeNumber] }
        : item,
    );
  }

  resetDataTracking() {
    this.coreDataLoaded.set(false);
    this.downstreamDataLoaded.set(false);
    this.impCoreDataLoaded.set(false);
    this.impDownstreamDataLoaded.set(false);
  }

  checkIfSupervisor() {
    let x = false;
    this.employeesService
      .getDirectlySupervisedEmployees(this.currentEmployee().employeeNumber)
      .subscribe({
        next: (result) => {
          x = result.length > 1 ? true : false;
          this.isSupervisor.set(x);
        },
      });
  }

  checkIfDirector() {
    this.employeesService.employeeIsDirector(this.currentEmployee().employeeNumber).subscribe({
      next: (result) => {
        this.isDirector.set(result);
      },
    });
  }

  addNewRequest(request: PTORequest) {
    this.pendingRequests.update((x) => [...x, request]);
  }

  updateRequest(request: PTORequest) {
    this.pendingRequests.update((x) =>
      x.map((y) => (y.id === request.id ? { ...y, ...request } : y)),
    );
  }

  approveRequest(request: PTORequest) {
    this.pendingRequests.update((x) => x.filter((y) => y.id !== request.id));
    this.approvedRequests.update((x) => [...x, request]);
  }

  removeRequest(id: number) {
    this.pendingRequests.update((x) => x.filter((y) => y.id !== id));
  }

  private loadCurrentUser(): void {
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        this.employeesService.getEmployeeByIdOrUsername(user.name).subscribe({
          next: (emp) => {
            this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
            this.currentEmployee.set(emp);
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

  private adjustHistoryDatesForTimezone(histories: PTOHistory[]): PTOHistory[] {
    const offsetMs = new Date().getTimezoneOffset() * 60000;
    return histories.map((h) => ({
      ...h,
      transactionDate: h.transactionDate + offsetMs,
    }));
  }

  private adjustHolidayDatesForTimezone(holidays: PTOHoliday[]): PTOHoliday[] {
    const offsetMs = new Date().getTimezoneOffset() * 60000;
    return holidays.map((h) => ({
      ...h,
      date: h.date + offsetMs,
    }));
  }
}
