import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { OutstandingARItem } from '../viewmodels/outstanding-ar';

@Injectable({
  providedIn: 'root',
})
export class OutstandingArService {
  private readonly http = inject(HttpClient);

  getOutstandingARAlerts(employeeNumber?: string) {
    const params = employeeNumber
      ? new HttpParams().set('projectManager', employeeNumber)
      : new HttpParams();

    return this.http.get<OutstandingARItem[]>(
      `${environment.apiUrl}/projectreview/outstandingar/alerts`,
      {
        params,
      },
    );
  }
}
