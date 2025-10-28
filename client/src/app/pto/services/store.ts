import { inject, Injectable, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { CurrentUserService } from '../../services/current-user/current-user-service';
import { PTOData } from '../viewmodels/pto-data';
import { PTOEmployee } from '../viewmodels/pto-employee';
import { PTOHistory } from '../viewmodels/pto-history';
import { PTOHoliday } from '../viewmodels/pto-holiday';
import { PTORequest } from '../viewmodels/pto-request';
import { EmployeesService } from './employees-service/employees-service';
import { RequestsService } from './requests-service/requests-service';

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
  public employeeSummaries = signal<PTOEmployee[]>([]);
  public employees = signal<PTOEmployee[]>([]);
  private delegates = signal<PTOEmployee[]>([]);
  public pendingRequests = signal<PTORequest[]>([]);
  public approvedRequests = signal<PTORequest[]>([]);
  public historicalRequests = signal<PTOHistory[]>([]);
  public holidays = signal<PTOHoliday[]>([]);

  private coreDataLoaded = signal<boolean>(false);
  private calendarDataLoaded = signal<boolean>(false);
  private downstreamDataLoaded = signal<boolean>(false);
  private impCoreDataLoaded = signal<boolean>(false);
  private impDownstreamDataLoaded = signal<boolean>(false);
  private employeesLoaded = signal<boolean>(false);
  public loadingDownstream = signal<boolean>(false);

  private coreData = signal<PTOData | null>(null);
  private calendarData = signal<PTOData | null>(null);
  private coreDownstreamData = signal<PTOData | null>(null);
  private impCoreData = signal<PTOData | null>(null);
  private impDownstreamData = signal<PTOData | null>(null);

  loadCoreData() {
    if (this.coreDataLoaded()) {
      this.employeeSummaries.set(this.coreData()!.ptoEmployees);
      this.pendingRequests.set(this.coreData()!.ptoPending);
      this.approvedRequests.set(this.coreData()!.ptoApproved);
      this.historicalRequests.set(this.coreData()!.ptoHistory);
    }
    this.currentUserService.getUser().subscribe({
      next: (employee) => {
        this.username.set(employee.name.replace('AHI\\', ''));
        this.employeesService.getEmployeeByIdOrUsername(this.username()).subscribe({
          next: (emp) => {
            this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
            this.currentEmployee.set(emp);
            this.checkIfSupervisor();
            this.checkIfAdmin();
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

  loadDownstreamData(employeeNumber: string, type: string) {
    this.loadingDownstream.set(true);
    if (type == 'self' && this.downstreamDataLoaded()) {
      this.employeeSummaries.set(this.coreDownstreamData()!.ptoEmployees);
      this.pendingRequests.set(this.coreDownstreamData()!.ptoPending);
      this.approvedRequests.set(this.coreDownstreamData()!.ptoApproved);
      this.historicalRequests.set(this.coreDownstreamData()!.ptoHistory);
    }
    if (type == 'impersonate' && this.impDownstreamDataLoaded()) {
      this.employeeSummaries.set(this.impDownstreamData()!.ptoEmployees);
      this.pendingRequests.set(this.impDownstreamData()!.ptoPending);
      this.approvedRequests.set(this.impDownstreamData()!.ptoApproved);
      this.historicalRequests.set(this.impDownstreamData()!.ptoHistory);
    }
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
              historical: this.requestsService.getPTOUsedYTDs(allEmps.map((x) => x.employeeNumber)),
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
                this.loadingDownstream.set(false);
              },
            });
          },
        });
      },
    });
  }

  impersonateCoreData(newId: string) {
    if (this.impCoreDataLoaded()) {
      this.employeeSummaries.set(this.impCoreData()!.ptoEmployees);
      this.pendingRequests.set(this.impCoreData()!.ptoPending);
      this.approvedRequests.set(this.impCoreData()!.ptoApproved);
      this.historicalRequests.set(this.impCoreData()!.ptoHistory);
    }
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

  loadCalendarData() {
    if (this.calendarDataLoaded()) {
      this.employeeSummaries.set(this.calendarData()!.ptoEmployees);
      this.pendingRequests.set(this.calendarData()!.ptoPending);
      this.approvedRequests.set(this.calendarData()!.ptoApproved);
      this.historicalRequests.set(this.calendarData()!.ptoHistory);
    }
    this.currentUserService.getUser().subscribe({
      next: (employee) => {
        this.username.set(employee.name.replace('AHI\\', ''));
        this.employeesService.getEmployeeByIdOrUsername(this.username()).subscribe({
          next: (emp) => {
            this.currentUserName.set(emp.firstName + ' ' + emp.lastName);
            this.currentEmployee.set(emp);
            this.checkIfSupervisor();
            this.checkIfAdmin();
            this.employeesService.getDirectlySupervisedEmployees(emp.employeeNumber).subscribe({
              next: (emps) => {
                this.employeesService.getPTODelegatesByIdForCalendar(emp.employeeNumber).subscribe({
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
                        this.employeeSummaries.set(allEmps);
                        this.pendingRequests.set(result.pending);
                        this.approvedRequests.set(result.approved);
                        this.historicalRequests.set(result.historical);
                        this.holidays.set(result.holidays);
                        this.calendarDataLoaded.set(true);

                        this.calendarData.set({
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

  checkIfAdmin() {
    let x = false;
    this.employeesService.employeeIsAdmin(this.currentEmployee().employeeNumber).subscribe({
      next: (result) => {
        x = result ?? false;
        this.isAdmin.set(x);
      },
    });
  }

  addNewRequest(request: PTORequest) {
    request.startDate = new Date(request.startDateUnix);
    request.endDate = new Date(request.endDateUnix);
    this.pendingRequests.update((x) => [...x, request]);
  }

  updateRequest(request: PTORequest) {
    this.pendingRequests.update((x) =>
      x.map((y) => (y.id === request.id ? { ...y, ...request } : y)),
    );
  }

  approveRequest(request: PTORequest) {
    request.startDate = new Date(new Date(request.startDateUnix).toLocaleString());
    request.endDate = new Date(new Date(request.endDateUnix).toLocaleString());

    this.pendingRequests.update((x) => x.filter((y) => y.id !== request.id));
    this.approvedRequests.update((x) => [...x, request]);
  }

  removeRequest(id: number) {
    this.pendingRequests.update((x) => x.filter((y) => y.id !== id));
  }
}
