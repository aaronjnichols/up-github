import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import { HierarchyResponse } from '../viewmodels/task';

@Injectable({ providedIn: 'root' })
export class VisionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker/vision`;

  getHierarchy(): Observable<HierarchyResponse> {
    return this.http.get<HierarchyResponse>(`${this.baseUrl}/hierarchy`);
  }
}
