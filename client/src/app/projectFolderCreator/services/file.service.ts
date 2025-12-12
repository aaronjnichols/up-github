import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { CreateFileRequest, FileViewModel } from '../viewmodels/file.view-model';

@Injectable({
  providedIn: 'root',
})
export class FileService {
  private readonly http = inject(HttpClient);

  create(request: CreateFileRequest) {
    const formData = new FormData();
    formData.append(
      'request',
      JSON.stringify({
        name: request.name,
        standardId: request.standardId,
        folderId: request.folderId,
      }),
    );
    formData.append('file', new Blob([request.fileData]), request.name);

    return this.http.post<FileViewModel>(
      `${environment.apiUrl}/projectfoldercreator/files`,
      formData,
    );
  }
}
