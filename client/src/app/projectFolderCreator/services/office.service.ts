import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  CreateOfficeRequest,
  OfficeDetailViewModel,
  OfficeViewModel,
  UpdateOfficeRequest,
} from '../viewmodels/office.view-model';

@Injectable({
  providedIn: 'root',
})
export class OfficeService {
  private readonly http = inject(HttpClient);

  getAll() {
    return this.http.get<OfficeViewModel[]>(
      `${environment.apiUrl}/projectfoldercreator/offices`,
    );
  }

  getById(id: number) {
    return this.http.get<OfficeDetailViewModel>(
      `${environment.apiUrl}/projectfoldercreator/offices/${id}`,
    );
  }

  create(request: CreateOfficeRequest) {
    return this.http.post<OfficeViewModel>(
      `${environment.apiUrl}/projectfoldercreator/offices`,
      request,
    );
  }

  update(id: number, request: UpdateOfficeRequest) {
    return this.http.put<OfficeViewModel>(
      `${environment.apiUrl}/projectfoldercreator/offices/${id}`,
      request,
    );
  }

  delete(id: number) {
    return this.http.delete<void>(
      `${environment.apiUrl}/projectfoldercreator/offices/${id}`,
    );
  }
}
