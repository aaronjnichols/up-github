import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import {
  ErrorCodeMappingCreateRequest,
  ErrorCodeMappingDto,
  ErrorCodeMappingUpdateRequest,
} from '../models/error-code-mapping.model';

@Injectable({
  providedIn: 'root',
})
export class ErrorCodeLookupService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/support/error-codes`;

  // Admin methods
  getAllMappings(includeInactive = true): Observable<ErrorCodeMappingDto[]> {
    return this.http.get<ErrorCodeMappingDto[]>(`${this.baseUrl}`, {
      params: {
        includeInactive: `${includeInactive}`,
      },
    });
  }

  createMapping(request: ErrorCodeMappingCreateRequest): Observable<ErrorCodeMappingDto> {
    return this.http.post<ErrorCodeMappingDto>(`${this.baseUrl}`, request);
  }

  updateMapping(
    id: number,
    request: ErrorCodeMappingUpdateRequest,
  ): Observable<ErrorCodeMappingDto> {
    return this.http.put<ErrorCodeMappingDto>(`${this.baseUrl}/${id}`, request);
  }

  deleteMapping(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
