import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class FileService {
  private readonly http = inject(HttpClient);
  private apiBaseUrl = '';

  constructor() {
    this.apiBaseUrl = environment.apiUrl;
  }

  getAttachment(id: number) {
    return this.http.get<FileAttachmentViewModel>(`${this.apiBaseUrl}/files/${id}`);
  }

  downloadAttachment(id: number) {
    return this.http.get(`${this.apiBaseUrl}/files/${id}/download`, { responseType: 'blob' });
  }

  uploadAttachment(file: File) {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<FileAttachmentViewModel>(`${this.apiBaseUrl}/files`, formData);
  }

  updateAttachment(id: number, file: File) {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.put<FileAttachmentViewModel>(`${this.apiBaseUrl}/files/${id}`, formData);
  }

  deleteAttachment(id: number) {
    return this.http.delete(`${this.apiBaseUrl}/files/${id}`);
  }
}
