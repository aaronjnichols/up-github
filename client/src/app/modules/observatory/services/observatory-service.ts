import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ObservatoryActivityLog } from 'app/modules/observatory/models/observatory-activity-log';
import { environment } from 'environments/environment';
import { of, tap } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class ObservatoryService {
  private static readonly cacheDurationMs = 5 * 60 * 1000;

  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/observatory`;
  private activeLogsCache: CacheEntry | null = null;
  private historicalLogsCache: CacheEntry | null = null;

  getLogs(historical = false, forceRefresh = false) {
    const now = Date.now();
    const cacheEntry = this.getCacheEntry(historical);

    if (!forceRefresh && cacheEntry !== null && cacheEntry.expiresAt > now) {
      return of(cacheEntry.logs);
    }

    return this.http
      .get<ObservatoryActivityLog[]>(`${this.apiUrl}/logs`, {
        params: { historical },
      })
      .pipe(
        tap((logs) => {
          this.setCacheEntry(historical, {
            logs,
            expiresAt: Date.now() + ObservatoryService.cacheDurationMs,
          });
        }),
      );
  }

  private getCacheEntry(historical: boolean) {
    if (historical) {
      return this.historicalLogsCache;
    }

    return this.activeLogsCache;
  }

  private setCacheEntry(historical: boolean, entry: CacheEntry) {
    if (historical) {
      this.historicalLogsCache = entry;
      return;
    }

    this.activeLogsCache = entry;
  }
}

type CacheEntry = {
  logs: ObservatoryActivityLog[];
  expiresAt: number;
};
