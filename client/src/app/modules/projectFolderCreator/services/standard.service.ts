import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  CreateStandardRequest,
  StandardDetailViewModel,
  StandardViewModel,
  UpdateStandardRequest,
} from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class StandardService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);

  getAll() {
    this.telemetryContextService.setOperationContext(
      'ProjectFolderCreator.Standard.Load',
      'project-folder-creator',
    );
    return this.http.get<StandardDetailViewModel[]>(
      `${environment.apiUrl}/projectfoldercreator/standards`,
    );
  }

  getById(id: number) {
    return this.http.get<StandardDetailViewModel>(
      `${environment.apiUrl}/projectfoldercreator/standards/${id}`,
    );
  }

  create(request: CreateStandardRequest) {
    return this.http.post<StandardViewModel>(
      `${environment.apiUrl}/projectfoldercreator/standards`,
      request,
    );
  }

  update(id: number, request: UpdateStandardRequest) {
    return this.http.put<StandardViewModel>(
      `${environment.apiUrl}/projectfoldercreator/standards/${id}`,
      request,
    );
  }

  delete(id: number) {
    return this.http.delete<void>(`${environment.apiUrl}/projectfoldercreator/standards/${id}`);
  }

  reset(id: number) {
    return this.http.put<void>(
      `${environment.apiUrl}/projectfoldercreator/standards/${id}/reset`,
      {},
    );
  }
}
