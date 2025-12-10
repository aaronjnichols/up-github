import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { AdminService } from 'app/modules/projectLocator/services/admin.service';
import {
  ProjectLocatorService,
  ServerFolderExpandedViewModel,
} from 'app/modules/projectLocator/services/project-locator.service';
import { IndexServerIndicesChart } from 'app/modules/projectLocator/views/admin/index-server-indices-chart';
import { IndexServersGrid } from 'app/modules/projectLocator/views/admin/index-servers-grid';
import { OverdueScanAlert } from 'app/modules/projectLocator/views/admin/overdue-scan-alert';
import { ServerFoldersGrid } from 'app/modules/projectLocator/views/admin/server-folders-grid';
import { ServersGrid } from 'app/modules/projectLocator/views/admin/servers-grid';
import { CurrentUserService } from 'app/services/current-user/current-user-service';

@Component({
  selector: 'app-project-locator-admin-index',
  imports: [
    IndexServerIndicesChart,
    IndexServersGrid,
    OverdueScanAlert,
    PageComponent,
    NavBar,
    ServerFoldersGrid,
    ServersGrid,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar
          [pageTitle]="'Project Locator Admin Panel'"
          [showFeedback]="false"
          [showHelp]="false"
        />
      </ng-template>
      <div class="flex flex-col flex-auto h-full">
        <div class="flex flex-1 flex-col h-full gap-y-4">
          @if (isLoading()) {
            <div class="flex flex-1 items-center justify-center">
              <span class="loading loading-spinner loading-lg"></span>
            </div>
          } @else {
            @if (overdueScans().length > 0 && showOverdueAlert()) {
              <app-overdue-scan-alert
                [overdueScans]="overdueScans()"
                (dismiss)="hideOverdueAlert()"
              />
            }
            <div class="flex flex-col flex-auto overflow-hidden pb-1">
              <div class="tabs tabs-box h-full">
                <label class="tab">
                  <input
                    [checked]="activeTab() === 'overview'"
                    (change)="activeTab.set('overview')"
                    type="radio"
                    name="tab"
                  />
                  <div class="flex gap-2">Overview</div>
                </label>
                <div class="tab-content bg-base-100 border-base-300 p-6">
                  @if (activeTab() === 'overview') {
                    <app-index-server-indices-chart
                      [indexServerIndices]="indexServerIndices()"
                      class="flex flex-auto flex-col h-full overflow-auto"
                    />
                  }
                </div>
                <label class="tab">
                  <input
                    [checked]="activeTab() === 'indexServers'"
                    (change)="activeTab.set('indexServers')"
                    type="radio"
                    name="tab"
                  />
                  <div class="flex gap-2">
                    Index Servers
                    <div class="badge badge-xs badge-info">{{ indexServers().length }}</div>
                  </div>
                </label>
                <div class="tab-content bg-base-100 border-base-300 p-6">
                  @if (activeTab() === 'indexServers') {
                    <app-index-servers-grid
                      [indexServers]="indexServers()"
                      class="flex flex-auto flex-col h-full"
                    />
                  }
                </div>

                <label class="tab">
                  <input
                    [checked]="activeTab() === 'servers'"
                    (change)="activeTab.set('servers')"
                    type="radio"
                    name="tab"
                  />
                  <div class="flex gap-2">
                    Servers
                    <div class="badge badge-xs badge-info">{{ servers().length }}</div>
                  </div>
                </label>
                <div class="tab-content bg-base-100 border-base-300 p-6">
                  @if (activeTab() === 'servers') {
                    <app-servers-grid
                      [servers]="servers()"
                      class="flex flex-auto flex-col h-full"
                    />
                  }
                </div>

                <label class="tab">
                  <input
                    [checked]="activeTab() === 'serverFolders'"
                    (change)="activeTab.set('serverFolders')"
                    type="radio"
                    name="tab"
                  />
                  <div class="flex gap-2">
                    Server Folders
                    <div class="badge badge-xs badge-info">{{ serverFolders().length }}</div>
                  </div>
                </label>
                <div class="tab-content bg-base-100 border-base-300 p-6">
                  @if (activeTab() === 'serverFolders') {
                    <app-server-folders-grid
                      [serverFolders]="serverFolders()"
                      [servers]="servers()"
                      [indexServers]="indexServers()"
                      class="flex flex-auto flex-col h-full"
                    />
                  }
                </div>
              </div>
            </div>
          }
        </div>
      </div>
    </app-page>
  `,
})
export class ProjectLocatorAdminIndex implements OnInit {
  private readonly adminService = inject(AdminService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly projectLocatorService = inject(ProjectLocatorService);
  private readonly router = inject(Router);

  protected activeTab = signal<'overview' | 'indexServers' | 'serverFolders' | 'servers'>(
    'overview',
  );
  protected isLoading = this.adminService.isLoading;
  protected indexServers = this.adminService.indexServers;
  protected indexServerIndices = this.adminService.indexServerIndices;
  protected servers = this.adminService.servers;
  protected showOverdueAlert = signal(true);

  protected overdueScans = computed(() => {
    const now = Date.now();
    const overdueList: ServerFolderExpandedViewModel[] = [];

    this.indexServers()
      .filter((x) => x.isEnabled)
      .forEach((server) => {
        if (server.serverFolders) {
          server.serverFolders.forEach((folder) => {
            if (folder.lastScanStartedUtc) {
              const lastScanTime = folder.lastScanStartedUtc;
              const minutesSinceLastScan = (now - lastScanTime) / (1000 * 60);
              if (minutesSinceLastScan > folder.minutesBetweenScans) {
                overdueList.push(folder);
              }
            }
          });
        }
      });

    return overdueList;
  });

  protected serverFolders = computed(() => {
    const results: ServerFolderExpandedViewModel[] = [];

    this.indexServers().forEach((indexServer) => {
      if (indexServer.serverFolders) {
        indexServer.serverFolders.forEach((serverFolder) => {
          serverFolder.indexServer = indexServer;
          results.push(serverFolder);
        });
      }
    });

    return results;
  });

  protected getLastScanTime(folder: ServerFolderExpandedViewModel): Date | null {
    return folder.lastScanStartedUtc ? new Date(folder.lastScanStartedUtc) : null;
  }

  protected getExpectedScanStartTime(folder: ServerFolderExpandedViewModel): Date | null {
    if (!folder.lastScanStartedUtc) return null;
    const lastScanTime = new Date(folder.lastScanStartedUtc).getTime();
    const expectedStartTime = lastScanTime + folder.minutesBetweenScans * 60 * 1000;
    return new Date(expectedStartTime);
  }

  protected hideOverdueAlert(): void {
    this.showOverdueAlert.set(false);
  }

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      const isAdmin = user.claims.includes('PROJECT_LOCATOR_ADMIN');

      if (!isAdmin) {
        this.router.navigate(['/project-locator']);
        return;
      }

      this.adminService.init();
      this.adminService.loadServers();
    });
  }
}
