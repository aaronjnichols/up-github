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
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';

@Injectable({
  providedIn: 'root',
})
export class DocumentProcessorService {
  private readonly http = inject(HttpClient);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly apiUrl = `${environment.apiUrl}/document-processor/document-groups`;
  private readonly searchUrl = `${environment.apiUrl}/document-processor/search`;

  getAccessibleDocumentGroups() {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.LoadAccessible',
      'document-processor',
    );
    return this.http.get<DocumentGroupResponse[]>(this.apiUrl);
  }

  getDocumentGroupSecurityGroups(documentGroupId: number) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.GroupSecurity.Load',
      'document-processor',
    );
    return this.http.get<DocumentGroupSecurityGroupResponse[]>(
      `${this.apiUrl}/${documentGroupId}/security`,
    );
  }

  createDocumentGroupSecurityGroup(
    documentGroupId: number,
    submission: DocumentGroupSecurityGroupSubmission,
  ) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.GroupSecurity.Create',
      'document-processor',
    );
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
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.GroupSecurity.Save',
      'document-processor',
    );
    return this.http.put<void>(`${this.apiUrl}/${documentGroupId}/security/${id}`, submission);
  }

  deleteDocumentGroupSecurityGroup(documentGroupId: number, id: number) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.GroupSecurity.Delete',
      'document-processor',
    );
    return this.http.delete<void>(`${this.apiUrl}/${documentGroupId}/security/${id}`);
  }

  getDocumentGroups() {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.LoadAll',
      'document-processor',
    );
    return this.http.get<DocumentGroupResponse[]>(this.apiUrl);
  }

  getDocumentGroup(code: string) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.Load',
      'document-processor',
    );
    return this.http.get<DocumentGroupResponse>(`${this.apiUrl}/${code}`);
  }

  getDocuments(code: string) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.LoadDocuments',
      'document-processor',
    );
    return this.http.get<DocumentResponse[]>(`${this.apiUrl}/${code}/documents`);
  }

  createDocumentGroup(request: CreateDocumentGroupRequest) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.Create',
      'document-processor',
    );
    return this.http.post<DocumentGroupResponse>(this.apiUrl, request);
  }

  updateDocumentGroup(code: string, request: UpdateDocumentGroupRequest) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.Save',
      'document-processor',
    );
    return this.http.put<DocumentGroupResponse>(`${this.apiUrl}/${code}`, request);
  }

  deleteDocumentGroup(code: string) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.Delete',
      'document-processor',
    );
    return this.http.delete<void>(`${this.apiUrl}/${code}`);
  }

  deleteDocument(code: string, documentId: number) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Document.Delete',
      'document-processor',
    );
    return this.http.delete<void>(`${this.apiUrl}/${code}/documents/${documentId}`);
  }

  uploadFiles(code: string, files: File[]) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Document.UploadStart',
      'document-processor',
    );
    const formData = new FormData();
    files.forEach((file) => {
      formData.append('files', file, file.name);
    });

    return this.http.post<void>(`${this.apiUrl}/${code}/files`, formData);
  }

  finalizeDocumentGroup(code: string) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Group.Process',
      'document-processor',
    );
    return this.http.post<void>(`${this.apiUrl}/${code}/finalize`, {});
  }

  searchDocuments(request: DocumentSearchRequest) {
    this.telemetryContextService.setOperationContext(
      'DocumentProcessor.Search.Submit',
      'document-processor',
    );
    return this.http.post<DocumentSearchResult>(this.searchUrl, request);
  }
}
