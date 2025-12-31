import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { OutstandingARItem } from 'app/modules/projectReview/viewmodels/outstanding-ar';
import { environment } from '../../../../environments/environment';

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
