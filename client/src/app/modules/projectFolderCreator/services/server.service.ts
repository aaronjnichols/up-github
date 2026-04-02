import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  CreateServerRequest,
  ServerDetailViewModel,
  ServerStandardRequest,
  ServerViewModel,
  UpdateServerRequest,
  ValidateScriptRequest,
} from 'app/modules/projectFolderCreator/viewmodels/server.view-model';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class ServerService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);

  getAll() {
    return this.http.get<ServerViewModel[]>(`${environment.apiUrl}/projectfoldercreator/servers`);
  }

  getById(id: number) {
    return this.http.get<ServerDetailViewModel>(
      `${environment.apiUrl}/projectfoldercreator/servers/${id}`,
    );
  }

  getByOfficeId(officeId: number) {
    return this.http.get<ServerViewModel[]>(
      `${environment.apiUrl}/projectfoldercreator/servers/office/${officeId}`,
    );
  }

  create(request: CreateServerRequest) {
    return this.http.post<ServerViewModel>(
      `${environment.apiUrl}/projectfoldercreator/servers`,
      request,
    );
  }

  update(id: number, request: UpdateServerRequest) {
    return this.http.put<ServerViewModel>(
      `${environment.apiUrl}/projectfoldercreator/servers/${id}`,
      request,
    );
  }

  delete(id: number) {
    return this.http.delete<void>(`${environment.apiUrl}/projectfoldercreator/servers/${id}`);
  }

  addStandard(serverId: number, request: ServerStandardRequest) {
    return this.http.post<void>(
      `${environment.apiUrl}/projectfoldercreator/servers/${serverId}/standards`,
      request,
    );
  }

  removeStandard(serverId: number, standardId: number) {
    return this.http.delete<void>(
      `${environment.apiUrl}/projectfoldercreator/servers/${serverId}/standards/${standardId}`,
    );
  }

  getDirectories(serverId: number) {
    this.telemetryContextService.setOperationContext(
      'ProjectFolderCreator.Project.LoadParentFolders',
      'project-folder-creator',
    );
    return this.http.get<string[]>(
      `${environment.apiUrl}/projectfoldercreator/servers/${serverId}/directories`,
    );
  }

  validateScriptPath(scriptPath: string) {
    const request: ValidateScriptRequest = { scriptPath };
    return this.http.post<boolean>(
      `${environment.apiUrl}/projectfoldercreator/servers/validate-script`,
      request,
    );
  }
}
