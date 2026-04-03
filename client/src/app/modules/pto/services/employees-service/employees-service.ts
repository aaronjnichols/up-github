import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { PTODelegate } from 'app/modules/pto/viewmodels/pto-delegate';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class EmployeesService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  getEmployees() {
    this.telemetryContextService.setOperationContext('PTO.Employee.LoadAll', 'pto');
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/all`);
  }

  getEmployeeByIdOrUsername(id: string) {
    this.telemetryContextService.setOperationContext('PTO.Employee.Load', 'pto');
    return this.http.get<PTOEmployee>(`${this.apiBaseUrl}/pto/employee/${id}`);
  }

  getEmployeesById(ids: string[]) {
    this.telemetryContextService.setOperationContext('PTO.Employee.LoadByIds', 'pto');
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employees/${ids}`);
  }

  employeeIsDirector(id: string) {
    this.telemetryContextService.setOperationContext('PTO.Employee.CheckDirector', 'pto');
    return this.http.get<boolean>(`${this.apiBaseUrl}/pto/employee/isDirector/${id}`);
  }

  getDirectlySupervisedEmployees(id: string) {
    this.telemetryContextService.setOperationContext('PTO.Employee.LoadDirectReports', 'pto');
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/direct/${id}`);
  }

  getEmployeesUnderSupervisor(id: string) {
    this.telemetryContextService.setOperationContext('PTO.Employee.LoadDownstream', 'pto');
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/indirect/${id}`);
  }

  getIndirectlySupervisedEmployees(id: string) {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/indirect/two-level/${id}`);
  }

  getPTODelegates() {
    this.telemetryContextService.setOperationContext('PTO.Delegate.LoadAll', 'pto');
    return this.http.get<PTODelegate[]>(`${this.apiBaseUrl}/pto/delegate/all`);
  }

  getPTODelegatesById(id: string) {
    this.telemetryContextService.setOperationContext('PTO.Delegate.LoadByEmployee', 'pto');
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/delegate/${id}`);
  }

  getPTODelegatesByIdForCalendar(id: string) {
    this.telemetryContextService.setOperationContext('PTO.Delegate.LoadCalendarByEmployee', 'pto');
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/delegate/calendar/${id}`);
  }

  addPTODelegate(delegate: PTODelegate) {
    this.telemetryContextService.setOperationContext('PTO.Delegate.Create', 'pto');
    return this.http.post(`${this.apiBaseUrl}/pto/delegate/add`, delegate);
  }

  deletePTODelegate(id: string) {
    this.telemetryContextService.setOperationContext('PTO.Delegate.Delete', 'pto');
    return this.http.post(`${this.apiBaseUrl}/pto/delegate/delete/${id}`, null);
  }
}
