import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';

export type DueDiligenceAoiSearchResult = {
  label: string;
  longitude: number;
  latitude: number;
};

@Injectable({
  providedIn: 'root',
})
export class DueDiligenceAoiSearchService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/duediligence/aoi-search`;

  search(query: string): Observable<DueDiligenceAoiSearchResult[]> {
    return this.http.get<DueDiligenceAoiSearchResult[]>(this.apiUrl, {
      params: {
        query,
      },
    });
  }
}
