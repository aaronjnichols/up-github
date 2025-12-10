import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  CreateFolderRequest,
  FolderViewModel,
  UpdateFolderRequest,
} from 'app/modules/projectFolderCreator/viewmodels/folder.view-model';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class FolderService {
  private readonly http = inject(HttpClient);

  getById(id: number) {
    return this.http.get<FolderViewModel>(
      `${environment.apiUrl}/projectfoldercreator/folders/${id}`,
    );
  }

  create(request: CreateFolderRequest) {
    return this.http.post<FolderViewModel>(
      `${environment.apiUrl}/projectfoldercreator/folders`,
      request,
    );
  }

  update(id: number, request: UpdateFolderRequest) {
    return this.http.put<FolderViewModel>(
      `${environment.apiUrl}/projectfoldercreator/folders/${id}`,
      request,
    );
  }

  delete(id: number) {
    return this.http.delete<void>(`${environment.apiUrl}/projectfoldercreator/folders/${id}`);
  }
}
