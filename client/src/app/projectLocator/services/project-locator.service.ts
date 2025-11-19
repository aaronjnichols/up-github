import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { IndexSearchResult } from '../viewmodels/indexSearchResult';

export type IndexServerBindingModel = {
  id?: number;
  name: string;
  description?: string;
  url: string;
  isEnabled: boolean;
};

export type IndexServerViewModel = {
  id: number;
  name: string;
  description: string;
  url: string;
  createdUtc: number;
  modifiedUtc: number;
  modifiedBy: string;
  isEnabled: boolean;
};

export type IndexServerExpandedViewModel = IndexServerViewModel & {
  serverFolders: ServerFolderExpandedViewModel[];
};

export type ServerViewModel = {
  id: number;
  name: string;
  description: string;
  createdUtc: number;
  modifiedUtc: number;
  modifiedBy: string;
  serverFolders?: ServerFolderViewModel[];
};

export type ServerFolderBindingModel = {
  id?: number;
  serverId: number;
  indexServerId: number;
  absolutePath: string;
  indexName: string;
  pathAlias: string;
  minutesBetweenScans: number;
  isEnabled: boolean;
};

export type ServerFolderViewModel = ServerFolderBindingModel & {
  lastScanStartedUtc?: number;
  lastScanFinishedUtc?: number;
  createdUtc: number;
  modifiedUtc: number;
  modifiedBy?: string;
  indexServer?: IndexServerViewModel;
};

export type ServerFolderExpandedViewModel = ServerFolderViewModel & {
  server?: ServerViewModel;
};

export type IndexServerConfig = {
  serverName: string;
  indices: string[];
};

export type IndexServerIndexViewModel = {
  name: string;
  status: string;
  /* The size, written in human-readable format (e.g., "114.3mb", "1.2gb") */
  size: string;
  documentCount: number;
};

@Injectable({
  providedIn: 'root',
})
export class ProjectLocatorService {
  private readonly http = inject(HttpClient);

  getCurrentUserIsAdmin() {
    return this.http.get<boolean>(`${environment.apiUrl}/projectlocator/users/current/is-admin`);
  }

  search(searchString: string) {
    return this.http.get<IndexSearchResult[]>(
      `${environment.apiUrl}/projectlocator/search/${encodeURIComponent(searchString)}`,
    );
  }

  getIndexServers() {
    return this.http.get<IndexServerViewModel[]>(
      `${environment.apiUrl}/projectlocator/indexservers`,
    );
  }

  getIndexServersExpanded() {
    return this.http.get<IndexServerExpandedViewModel[]>(
      `${environment.apiUrl}/projectlocator/indexservers-expanded`,
    );
  }

  getIndexServerById(id: number) {
    return this.http.get<IndexServerViewModel>(
      `${environment.apiUrl}/projectlocator/indexservers/${id}`,
    );
  }

  getIndices(id: number) {
    return this.http.get<IndexServerIndexViewModel[]>(
      `${environment.apiUrl}/projectlocator/indexservers/${id}/indices`,
    );
  }

  deleteIndex(id: number, indexName: string) {
    return this.http.delete(
      `${environment.apiUrl}/projectlocator/indexservers/${id}/indices/${encodeURIComponent(indexName)}`,
    );
  }

  getIndexServerConfig(serverName: string) {
    return this.http.get<IndexServerConfig>(
      `${environment.apiUrl}/projectlocator/indexservers/config/${encodeURIComponent(serverName)}`,
    );
  }

  addIndexServer(indexServer: IndexServerBindingModel) {
    return this.http.post<IndexServerViewModel>(
      `${environment.apiUrl}/projectlocator/indexservers`,
      indexServer,
    );
  }

  updateIndexServer(id: number, indexServer: IndexServerBindingModel) {
    return this.http.put<IndexServerViewModel>(
      `${environment.apiUrl}/projectlocator/indexservers/${id}`,
      indexServer,
    );
  }

  removeIndexServer(id: number) {
    return this.http.delete(`${environment.apiUrl}/projectlocator/indexservers/${id}`);
  }

  getServers() {
    return this.http.get<ServerViewModel[]>(`${environment.apiUrl}/projectlocator/servers`);
  }

  addServer(server: ServerViewModel) {
    return this.http.post<ServerViewModel>(`${environment.apiUrl}/projectlocator/servers`, server);
  }

  updateServer(server: ServerViewModel) {
    return this.http.put<ServerViewModel>(
      `${environment.apiUrl}/projectlocator/servers/${server.id}`,
      server,
    );
  }

  removeServer(id: number) {
    return this.http.delete(`${environment.apiUrl}/projectlocator/servers/${id}`);
  }

  getServerFolders() {
    return this.http.get<ServerFolderViewModel[]>(
      `${environment.apiUrl}/projectlocator/serverfolders`,
    );
  }

  getServerFolderById(id: number) {
    return this.http.get<ServerFolderViewModel>(
      `${environment.apiUrl}/projectlocator/serverfolders/${id}`,
    );
  }

  addServerFolder(serverFolder: ServerFolderBindingModel) {
    return this.http.post<ServerFolderViewModel>(
      `${environment.apiUrl}/projectlocator/serverfolders`,
      serverFolder,
    );
  }

  updateServerFolder(serverFolder: ServerFolderViewModel) {
    return this.http.put<ServerFolderViewModel>(
      `${environment.apiUrl}/projectlocator/serverfolders/${serverFolder.id}`,
      serverFolder,
    );
  }

  removeServerFolder(id: number) {
    return this.http.delete(`${environment.apiUrl}/projectlocator/serverfolders/${id}`);
  }
}
