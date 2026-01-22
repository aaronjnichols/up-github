import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { OutstandingARItem } from 'app/modules/projectReview/viewmodels/outstanding-ar';
import { environment } from '../../../../environments/environment';
import { ARAgingItem } from '../viewmodels/arAgingItem';
import { ARCollectionItem } from '../viewmodels/arCollectionItem';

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

  getARCollections(projectManagerEmployeeNumber?: string) {
    const params = projectManagerEmployeeNumber
      ? new HttpParams().set('projectManager', projectManagerEmployeeNumber)
      : new HttpParams();

    return this.http.get<ARCollectionItem[]>(
      `${environment.apiUrl}/projectreview/outstandingar/collections/${projectManagerEmployeeNumber}`,
      {
        params,
      },
    );
  }

  getARAging(projectManagerEmployeeNumber?: string | null) {
    if (projectManagerEmployeeNumber != null) {
      const params = projectManagerEmployeeNumber
        ? new HttpParams().set('projectManagerEmployeeNumber', projectManagerEmployeeNumber)
        : new HttpParams();

      return this.http.get<ARAgingItem[]>(
        `${environment.apiUrl}/projectreview/outstandingar/aging`,
        {
          params,
        },
      );
    }

    return this.http.get<ARAgingItem[]>(`${environment.apiUrl}/projectreview/outstandingar/aging`);
  }
}
