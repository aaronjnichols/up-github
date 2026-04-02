import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { PTODelegate } from 'app/modules/pto/viewmodels/pto-delegate';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class EmployeesService {
  private readonly http = inject(HttpClient);
  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  getEmployees() {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/all`);
  }

  getEmployeeByIdOrUsername(id: string) {
    return this.http.get<PTOEmployee>(`${this.apiBaseUrl}/pto/employee/${id}`);
  }

  getEmployeesById(ids: string[]) {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employees/${ids}`);
  }

  employeeIsDirector(id: string) {
    return this.http.get<boolean>(`${this.apiBaseUrl}/pto/employee/isDirector/${id}`);
  }

  getDirectlySupervisedEmployees(id: string) {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/direct/${id}`);
  }

  getEmployeesUnderSupervisor(id: string) {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/indirect/${id}`);
  }

  getIndirectlySupervisedEmployees(id: string) {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/employee/indirect/two-level/${id}`);
  }

  getPTODelegates() {
    return this.http.get<PTODelegate[]>(`${this.apiBaseUrl}/pto/delegate/all`);
  }

  getPTODelegatesById(id: string) {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/delegate/${id}`);
  }

  getPTODelegatesByIdForCalendar(id: string) {
    return this.http.get<PTOEmployee[]>(`${this.apiBaseUrl}/pto/delegate/calendar/${id}`);
  }

  addPTODelegate(delegate: PTODelegate) {
    return this.http.post(`${this.apiBaseUrl}/pto/delegate/add`, delegate);
  }

  deletePTODelegate(id: string) {
    return this.http.post(`${this.apiBaseUrl}/pto/delegate/delete/${id}`, null);
  }
}
