import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';

export type MailboxConnection = {
  id: number;
  projectId: number;
  mailboxEmail: string;
  mailboxDisplayName?: string;
  deleteProcessedEmails: boolean;
  onlyNewEmails: boolean;
  initialImportStartUtc?: number;
  isEnabled: boolean;
  lastPollUtc?: number;
  connectedByDisplayName: string;
  createdUtc: number;
};

export type SharedMailboxSearchResult = {
  id: string;
  displayName: string;
  email: string;
};

export type MailboxPreviewSampleEmail = {
  messageId?: string;
  subject?: string;
  fromEmail?: string;
  fromDisplayName?: string;
  receivedUtc?: number;
  classification: 'task' | 'comment' | 'reference-only';
};

export type MailboxPreviewResponse = {
  sampleMode: 'importable' | 'referenceOnly';
  taskCount: number;
  sampleEmails: MailboxPreviewSampleEmail[];
};

@Injectable({ providedIn: 'root' })
export class MailboxConnectionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/task-tracker`;

  getConnection(projectId: number) {
    return this.http.get<MailboxConnection | null>(
      `${this.baseUrl}/projects/${projectId}/mailbox-connection`,
    );
  }

  connectMailbox(
    projectId: number,
    request: {
      mailboxEmail: string;
      mailboxDisplayName: string;
      mailboxUserId: string;
      deleteProcessedEmails: boolean;
      onlyNewEmails: boolean;
      initialImportStartUtc?: number;
    },
  ) {
    return this.http.post<MailboxConnection>(
      `${this.baseUrl}/projects/${projectId}/mailbox-connection`,
      request,
    );
  }

  previewMailbox(
    projectId: number,
    request: {
      mailboxUserId: string;
      mailboxEmail: string;
      mailboxDisplayName: string;
      onlyNewEmails: boolean;
      initialImportStartUtc?: number;
    },
  ) {
    return this.http.post<MailboxPreviewResponse>(
      `${this.baseUrl}/projects/${projectId}/mailbox-preview`,
      request,
    );
  }

  updateMailbox(projectId: number, request: { deleteProcessedEmails: boolean }) {
    return this.http.put<MailboxConnection>(
      `${this.baseUrl}/projects/${projectId}/mailbox-connection`,
      request,
    );
  }

  disconnectMailbox(projectId: number) {
    return this.http.delete<void>(`${this.baseUrl}/projects/${projectId}/mailbox-connection`);
  }

  searchSharedMailboxes(projectId: number, searchTerm: string) {
    return this.http.get<SharedMailboxSearchResult[]>(
      `${this.baseUrl}/projects/${projectId}/shared-mailboxes`,
      {
        params: { search: searchTerm },
      },
    );
  }
}
