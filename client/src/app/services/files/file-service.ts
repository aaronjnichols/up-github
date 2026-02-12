import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class FileService {
  private readonly http = inject(HttpClient);

  private readonly apiBaseUrl = `${environment.apiUrl}/duediligence/files`;

  getAttachment(id: number) {
    return this.http.get<FileAttachmentViewModel>(`${this.apiBaseUrl}/${id}`);
  }

  downloadAttachment(id: number, containerName?: string) {
    let params = new HttpParams();
    if (containerName) {
      params = params.set('containerName', containerName);
    }
    return this.http.get(`${this.apiBaseUrl}/${id}/download`, {
      params,
      responseType: 'blob',
    });
  }

  uploadAttachment(file: File, containerName?: string) {
    const formData = new FormData();
    formData.append('file', file);
    if (containerName) {
      formData.append('containerName', containerName);
    }
    return this.http.post<FileAttachmentViewModel>(`${this.apiBaseUrl}`, formData);
  }

  updateAttachment(id: number, file: File, containerName?: string) {
    const formData = new FormData();
    formData.append('file', file);
    if (containerName) {
      formData.append('containerName', containerName);
    }
    return this.http.put<FileAttachmentViewModel>(`${this.apiBaseUrl}/${id}`, formData);
  }

  deleteAttachment(id: number, containerName?: string) {
    let params = new HttpParams();
    if (containerName) {
      params = params.set('containerName', containerName);
    }
    return this.http.delete(`${this.apiBaseUrl}/${id}`, { params });
  }
}
