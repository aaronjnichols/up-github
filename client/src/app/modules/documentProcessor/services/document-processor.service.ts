import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  DocumentGroupSecurityGroupResponse,
  DocumentGroupSecurityGroupSubmission,
} from 'app/modules/documentProcessor/viewmodels/document-group-security.viewmodel';
import {
  CreateDocumentGroupRequest,
  DocumentGroupResponse,
  DocumentResponse,
  UpdateDocumentGroupRequest,
} from 'app/modules/documentProcessor/viewmodels/document-group.viewmodel';
import {
  DocumentSearchRequest,
  DocumentSearchResult,
} from 'app/modules/documentProcessor/viewmodels/document-search.viewmodel';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class DocumentProcessorService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/document-processor/document-groups`;
  private readonly searchUrl = `${environment.apiUrl}/document-processor/search`;

  getAccessibleDocumentGroups() {
    return this.http.get<DocumentGroupResponse[]>(this.apiUrl);
  }

  getDocumentGroupSecurityGroups(documentGroupId: number) {
    return this.http.get<DocumentGroupSecurityGroupResponse[]>(
      `${this.apiUrl}/${documentGroupId}/security`,
    );
  }

  createDocumentGroupSecurityGroup(
    documentGroupId: number,
    submission: DocumentGroupSecurityGroupSubmission,
  ) {
    return this.http.post<DocumentGroupSecurityGroupResponse>(
      `${this.apiUrl}/${documentGroupId}/security`,
      submission,
    );
  }

  updateDocumentGroupSecurityGroup(
    documentGroupId: number,
    id: number,
    submission: DocumentGroupSecurityGroupSubmission,
  ) {
    return this.http.put<void>(`${this.apiUrl}/${documentGroupId}/security/${id}`, submission);
  }

  deleteDocumentGroupSecurityGroup(documentGroupId: number, id: number) {
    return this.http.delete<void>(`${this.apiUrl}/${documentGroupId}/security/${id}`);
  }

  getDocumentGroups() {
    return this.http.get<DocumentGroupResponse[]>(this.apiUrl);
  }

  getDocumentGroup(code: string) {
    return this.http.get<DocumentGroupResponse>(`${this.apiUrl}/${code}`);
  }

  getDocuments(code: string) {
    return this.http.get<DocumentResponse[]>(`${this.apiUrl}/${code}/documents`);
  }

  createDocumentGroup(request: CreateDocumentGroupRequest) {
    return this.http.post<DocumentGroupResponse>(this.apiUrl, request);
  }

  updateDocumentGroup(code: string, request: UpdateDocumentGroupRequest) {
    return this.http.put<DocumentGroupResponse>(`${this.apiUrl}/${code}`, request);
  }

  deleteDocumentGroup(code: string) {
    return this.http.delete<void>(`${this.apiUrl}/${code}`);
  }

  deleteDocument(code: string, documentId: number) {
    return this.http.delete<void>(`${this.apiUrl}/${code}/documents/${documentId}`);
  }

  uploadFiles(code: string, files: File[]) {
    const formData = new FormData();
    files.forEach((file) => {
      formData.append('files', file, file.name);
    });

    return this.http.post<void>(`${this.apiUrl}/${code}/files`, formData);
  }

  finalizeDocumentGroup(code: string) {
    return this.http.post<void>(`${this.apiUrl}/${code}/finalize`, {});
  }

  searchDocuments(request: DocumentSearchRequest) {
    return this.http.post<DocumentSearchResult>(this.searchUrl, request);
  }
}
