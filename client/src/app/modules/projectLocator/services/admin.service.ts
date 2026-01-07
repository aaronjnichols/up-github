import { computed, inject, Injectable, signal } from '@angular/core';
import {
  IndexServerExpandedViewModel,
  IndexServerIndexViewModel,
  ProjectLocatorService,
  ServerFolderExpandedViewModel,
  ServerViewModel,
} from 'app/modules/projectLocator/services/project-locator.service';
import { forkJoin } from 'rxjs';
import { map } from 'rxjs/operators';

export type IndexServerIndicesViewModel = {
  indexServer: IndexServerExpandedViewModel;
  indices: IndexServerIndexViewModel[];
};

@Injectable({
  providedIn: 'root',
})
export class AdminService {
  private readonly projectLocatorService = inject(ProjectLocatorService);

  private readonly _indexServers = signal<IndexServerExpandedViewModel[]>([]);
  private readonly _indexServersLoading = signal(false);
  private readonly _indexServerIndices = signal<IndexServerIndicesViewModel[]>([]);
  private readonly _indexServerIndicesLoading = signal(false);
  private readonly _servers = signal<ServerViewModel[]>([]);
  private readonly _serversLoading = signal(false);

  public readonly indexServers = this._indexServers.asReadonly();
  public readonly indexServersLoading = this._indexServersLoading.asReadonly();
  public readonly indexServerIndices = this._indexServerIndices.asReadonly();
  public readonly indexServerIndicesLoading = this._indexServerIndicesLoading.asReadonly();
  public readonly servers = this._servers.asReadonly();
  public readonly serversLoading = this._serversLoading.asReadonly();

  public readonly serverFolders = computed(() => {
    const results: ServerFolderExpandedViewModel[] = [];

    this._indexServers().forEach((indexServer) => {
      if (indexServer.serverFolders) {
        indexServer.serverFolders.forEach((serverFolder) => {
          serverFolder.indexServer = indexServer;
          results.push(serverFolder as ServerFolderExpandedViewModel);
        });
      }
    });

    return results;
  });

  public readonly isLoading = computed(() => {
    return (
      this._indexServersLoading() || this._indexServerIndicesLoading() || this._serversLoading()
    );
  });

  init() {
    this.loadIndexServers();
  }

  loadIndexServers() {
    this._indexServersLoading.set(true);

    this.projectLocatorService.getIndexServersExpanded().subscribe({
      next: (indexServers) => {
        this._indexServers.set(indexServers);
        this._indexServersLoading.set(false);
        this.loadIndices(indexServers);
      },
      error: () => {
        this._indexServersLoading.set(false);
      },
    });
  }

  loadIndices(indexServers: IndexServerExpandedViewModel[]) {
    const requests = indexServers
      .filter((x) => x.isEnabled)
      .map((server) =>
        this.projectLocatorService.getIndices(server.id).pipe(
          map((indices) => ({
            indexServer: server,
            indices: indices,
          })),
        ),
      );

    if (requests.length === 0) {
      this._indexServerIndices.set([]);
      this._indexServerIndicesLoading.set(false);
      return;
    }

    this._indexServerIndicesLoading.set(true);

    forkJoin(requests).subscribe({
      next: (results) => {
        this._indexServerIndices.set(results);
        this._indexServerIndicesLoading.set(false);
      },
      error: () => {
        this._indexServerIndicesLoading.set(false);
      },
    });
  }

  loadServers() {
    this._serversLoading.set(true);

    this.projectLocatorService.getServers().subscribe({
      next: (servers) => {
        this._servers.set(servers);
        this._serversLoading.set(false);
      },
      error: () => {
        this._serversLoading.set(false);
      },
    });
  }

  saveIndexServer() {
    this.loadIndexServers();
    this.loadServers();
  }

  saveServer() {
    this.loadServers();
  }

  saveServerFolder() {
    this.loadIndexServers();
    this.loadServers();
  }
}
