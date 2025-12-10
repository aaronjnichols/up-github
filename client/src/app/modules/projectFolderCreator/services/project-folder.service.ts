import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  CreateProjectFolderRequest,
  ProjectFolderQueueEntryViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/project-folder.view-model';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class ProjectFolderService {
  private readonly http = inject(HttpClient);

  getProjectFolders(skip?: number, take?: number) {
    skip = skip ?? 0;
    take = take ?? 1000;
    return this.http.get<ProjectFolderQueueEntryViewModel[]>(
      `${environment.apiUrl}/projectfoldercreator/projectfolders?skip=${skip}&take=${take}`,
    );
  }

  getProjectFolderLog(id: number) {
    return this.http.get<string>(
      `${environment.apiUrl}/projectfoldercreator/projectfolders/${id}/log`,
    );
  }

  createProjectFolders(request: CreateProjectFolderRequest) {
    return this.http.post<void>(
      `${environment.apiUrl}/projectfoldercreator/projectfolders`,
      request,
    );
  }
}
