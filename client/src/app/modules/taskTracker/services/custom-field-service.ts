import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import { Observable } from 'rxjs';
import {
  CreateCustomFieldRequest,
  CustomFieldDefinition,
  CustomFieldOption,
  UpdateCustomFieldRequest,
} from '../viewmodels/custom-field';

@Injectable({ providedIn: 'root' })
export class CustomFieldService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker`;

  getProjectCustomFields(projectId: number): Observable<CustomFieldDefinition[]> {
    return this.http.get<CustomFieldDefinition[]>(
      `${this.baseUrl}/projects/${projectId}/custom-fields`,
    );
  }

  getPersonalCustomFields(): Observable<CustomFieldDefinition[]> {
    return this.http.get<CustomFieldDefinition[]>(`${this.baseUrl}/custom-fields/personal`);
  }

  reorderProjectCustomFields(projectId: number, ids: number[]): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/projects/${projectId}/custom-fields/reorder`, {
      fieldIds: ids,
    });
  }

  reorderPersonalCustomFields(ids: number[]): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/custom-fields/personal/reorder`, {
      fieldIds: ids,
    });
  }

  createCustomField(request: CreateCustomFieldRequest): Observable<CustomFieldDefinition> {
    return this.http.post<CustomFieldDefinition>(`${this.baseUrl}/custom-fields`, request);
  }

  updateCustomField(
    id: number,
    request: UpdateCustomFieldRequest,
  ): Observable<CustomFieldDefinition> {
    return this.http.put<CustomFieldDefinition>(`${this.baseUrl}/custom-fields/${id}`, request);
  }

  deleteCustomField(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/custom-fields/${id}`);
  }

  addOption(fieldId: number, value: string): Observable<CustomFieldOption> {
    return this.http.post<CustomFieldOption>(`${this.baseUrl}/custom-fields/${fieldId}/options`, {
      value,
    });
  }

  deleteOption(optionId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/custom-fields/options/${optionId}`);
  }
}
