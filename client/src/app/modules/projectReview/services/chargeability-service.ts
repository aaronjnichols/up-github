import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment.development';
import { ChargeabilityDailySummaryResult } from '../viewmodels/chargeabilityDailySummaryResult';
import { ChargeabilityResult } from '../viewmodels/chargeabilityResult';
import { ChargeabilityWeekSummaryGrouped } from '../viewmodels/chargeabilityWeekSummaryGrouped';

@Injectable({
  providedIn: 'root',
})
export class ChargeabilityService {
  private readonly http = inject(HttpClient);

  getChargeabilityResult(employeeNumber: string) {
    const params = employeeNumber
      ? new HttpParams().set('projectManager', employeeNumber)
      : new HttpParams();

    return this.http.get<ChargeabilityResult[]>(`${this.getRootUrl()}/`, {
      params,
    });
  }

  getChargeabilityWeekSummary(employeeNumber: string) {
    const params = employeeNumber
      ? new HttpParams().set('projectManager', employeeNumber)
      : new HttpParams();

    return this.http.get<ChargeabilityWeekSummaryGrouped[]>(`${this.getRootUrl()}/summaries`, {
      params,
    });
  }

  getChargeabilityReport(monday: Date, employeeNumber: string) {
    const params = new HttpParams().set('monday', monday.toISOString());

    if (employeeNumber) {
      return this.http.get<ChargeabilityDailySummaryResult[]>(
        `${this.getRootUrl()}/weeklyChargeabilityReport`,
        {
          params: params.set('projectManager', employeeNumber),
        },
      );
    }

    return this.http.get<ChargeabilityDailySummaryResult[]>(
      `${this.getRootUrl()}/weeklyChargeabilityReport`,
      {
        params,
      },
    );
  }

  private getRootUrl(): string {
    return `${environment.apiUrl}/projectreview/chargeability`;
  }
}
