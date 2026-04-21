import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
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
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly baseUrl = `${environment.apiUrl}/support/error-codes`;

  // Admin methods
  getAllMappings(includeInactive = true): Observable<ErrorCodeMappingDto[]> {
    this.telemetryContextService.setOperationContext('Support.ErrorCode.LoadMappings', 'support');
    return this.http.get<ErrorCodeMappingDto[]>(`${this.baseUrl}`, {
      params: {
        includeInactive: `${includeInactive}`,
      },
    });
  }

  createMapping(request: ErrorCodeMappingCreateRequest): Observable<ErrorCodeMappingDto> {
    this.telemetryContextService.setOperationContext('Support.ErrorCode.CreateMapping', 'support');
    return this.http.post<ErrorCodeMappingDto>(`${this.baseUrl}`, request);
  }

  updateMapping(
    id: number,
    request: ErrorCodeMappingUpdateRequest,
  ): Observable<ErrorCodeMappingDto> {
    this.telemetryContextService.setOperationContext('Support.ErrorCode.SaveMapping', 'support');
    return this.http.put<ErrorCodeMappingDto>(`${this.baseUrl}/${id}`, request);
  }

  deleteMapping(id: number): Observable<void> {
    this.telemetryContextService.setOperationContext('Support.ErrorCode.DeleteMapping', 'support');
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
