import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  CreateProjectFolderRequest,
  ProjectFolderQueueEntryViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/project-folder.view-model';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class ProjectFolderService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);

  getProjectFolders(skip?: number, take?: number) {
    this.telemetryContextService.setOperationContext(
      'ProjectFolderCreator.Project.LoadQueue',
      'project-folder-creator',
    );
    skip = skip ?? 0;
    take = take ?? 1000;
    return this.http.get<ProjectFolderQueueEntryViewModel[]>(
      `${environment.apiUrl}/projectfoldercreator/projectfolders?skip=${skip}&take=${take}`,
    );
  }

  getProjectFolderLog(id: number) {
    this.telemetryContextService.setOperationContext(
      'ProjectFolderCreator.Project.LoadLog',
      'project-folder-creator',
    );
    return this.http.get<string>(
      `${environment.apiUrl}/projectfoldercreator/projectfolders/${id}/log`,
    );
  }

  createProjectFolders(request: CreateProjectFolderRequest) {
    this.telemetryContextService.setOperationContext(
      'ProjectFolderCreator.Project.Create',
      'project-folder-creator',
    );
    return this.http.post<void>(
      `${environment.apiUrl}/projectfoldercreator/projectfolders`,
      request,
    );
  }
}
