import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, of, tap } from 'rxjs';
import { environment } from './environment';
import { ObservatoryActivityLog } from './observatory-activity-log';

interface CacheEntry {
  historical: boolean;
  fetchedAt: number;
  value: ObservatoryActivityLog[];
}

@Injectable({ providedIn: 'root' })
export class ObservatoryService {
  private readonly http = inject(HttpClient);
  private cache: CacheEntry[] = [];

  getLogs(historical = false, forceRefresh = false): Observable<ObservatoryActivityLog[]> {
    const cached = this.cache.find((entry) => entry.historical === historical);
    if (!forceRefresh && cached && Date.now() - cached.fetchedAt < 5 * 60_000) {
      return of(cached.value);
    }

    return this.http
      .get<ObservatoryActivityLog[]>(
        `${environment.apiUrl}/observatory/logs?historical=${historical}`,
      )
      .pipe(
        tap((value) => {
          this.cache = this.cache.filter((entry) => entry.historical !== historical);
          this.cache.push({
            historical,
            fetchedAt: Date.now(),
            value,
          });
        }),
      );
  }
}
