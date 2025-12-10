import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { TourDriver } from 'app/components/tour-driver/tour-driver';
import { CreateStandardFormComponent } from 'app/modules/projectFolderCreator/components/create-standard-form/create-standard-form';
import { OfficeFormComponent } from 'app/modules/projectFolderCreator/components/office-form/office-form';
import { OfficeListComponent } from 'app/modules/projectFolderCreator/components/office-list/office-list';
import { ProjectFolderCreatorNavBar } from 'app/modules/projectFolderCreator/components/project-folder-creator-nav-bar/project-folder-creator-nav-bar';
import { ServerFormComponent } from 'app/modules/projectFolderCreator/components/server-form/server-form';
import { ServerListComponent } from 'app/modules/projectFolderCreator/components/server-list/server-list';
import { StandardDetailsComponent } from 'app/modules/projectFolderCreator/components/standard-details/standard-details';
import { OfficeService } from 'app/modules/projectFolderCreator/services/office.service';
import { ServerService } from 'app/modules/projectFolderCreator/services/server.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import {
  OfficeDetailViewModel,
  OfficeViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/office.view-model';
import {
  ServerDetailViewModel,
  ServerViewModel,
} from 'app/modules/projectFolderCreator/viewmodels/server.view-model';
import { StandardDetailViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TourConfig } from 'app/services/tour-service/tour-service';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-project-folder-creator-admin',
  imports: [
    Button,
    CreateStandardFormComponent,
    Icon,
    Modal,
    OfficeFormComponent,
    OfficeListComponent,
    PageComponent,
    ProjectFolderCreatorNavBar,
    ServerFormComponent,
    ServerListComponent,
    StandardDetailsComponent,
    TourDriver,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-project-folder-creator-nav-bar [isAdmin]="isAdmin()" (helpRequested)="showTour()" />
      </ng-template>
      <div>
        <div class="mb-6 flex gap-2 items-center">
          <div class="flex-1 tabs tabs-box">
            <button
              id="standards-tab"
              class="tab"
              [class.tab-active]="selectedTab() === 'Standards'"
              (click)="selectTab('Standards')"
            >
              Standards
            </button>
            <button
              id="servers-tab"
              class="tab"
              [class.tab-active]="selectedTab() === 'Servers'"
              (click)="selectTab('Servers')"
            >
              Servers
            </button>
            <button
              id="offices-tab"
              class="tab"
              [class.tab-active]="selectedTab() === 'Offices'"
              (click)="selectTab('Offices')"
            >
              Offices
            </button>
          </div>
          <app-button
            id="refresh-button"
            (click)="refresh()"
            text="Refresh"
            icon="refresh"
            color="Secondary"
            classes="btn-soft"
          />
        </div>

        @if (selectedTab() === 'Standards') {
          @if (isLoading()) {
            <div class="flex justify-center items-center h-64">
              <span class="loading loading-spinner loading-lg"></span>
            </div>
          } @else {
            <app-button
              id="create-standard-button"
              text="Create New Standard"
              icon="add"
              color="Primary"
              [fab]="true"
              (click)="openCreateModal()"
            />
            @if (standards().length === 0) {
              <div class="card bg-base-200 border border-base-300">
                <div class="card-body text-center">
                  <p class="text-base-content/60">
                    No standards found. Create your first standard to get started.
                  </p>
                </div>
              </div>
            } @else {
              <div class="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
                @for (standard of standards(); track standard.id) {
                  <div
                    class="card bg-base-200 border border-base-300 shadow-sm hover:shadow-md transition-shadow"
                  >
                    <div class="card-body">
                      <h2 class="card-title text-lg">{{ standard.name }}</h2>
                      <div class="flex gap-2 mt-2">
                        <span class="badge badge-sm badge-info">
                          {{ standard.folders.length || 0 }} folders
                        </span>
                        <span class="badge badge-sm badge-warning">
                          {{ standard.files.length || 0 }} files
                        </span>
                        <span class="badge badge-sm badge-success">
                          {{ standard.servers.length || 0 }} servers
                        </span>
                      </div>
                      <div class="card-actions justify-end mt-4">
                        <app-button
                          text="View Details"
                          color="Primary"
                          classes="btn-sm"
                          (click)="viewStandard(standard)"
                        />
                      </div>
                    </div>
                  </div>
                }
              </div>
            }
          }
        } @else if (selectedTab() === 'Servers') {
          <app-server-list
            [servers]="servers()"
            (add)="openCreateServerModal()"
            (edit)="openEditServerModal($event)"
            (delete)="openDeleteServerModal($event)"
          />
        } @else if (selectedTab() === 'Offices') {
          <app-office-list
            [items]="offices()"
            (add)="openCreateOfficeModal()"
            (edit)="openEditOfficeModal($event)"
            (delete)="openDeleteOfficeModal($event)"
            (refreshed)="setOffices($event)"
          />
        }
      </div>
    </app-page>

    <app-modal title="Create New Standard" [(visible)]="isCreateModalVisible" width="Large">
      @if (isCreateModalVisible()) {
        <app-create-standard-form
          [(errorMessage)]="errorMessage"
          (success)="onStandardCreated()"
          (cancelled)="closeCreateModal()"
        />
      }
    </app-modal>

    <app-standard-details
      [servers]="servers()"
      [selectedStandard]="selectedStandard()"
      [(visible)]="isStandardDetailModalVisible"
      (deleted)="standardDeleted()"
      (updated)="loadStandards()"
      (serversUpdated)="onServersUpdated($event)"
      (standardUpdated)="onStandardUpdated($event)"
    />

    <app-modal title="Create Office" [(visible)]="isCreateOfficeModalVisible" width="Medium">
      @if (isCreateOfficeModalVisible()) {
        <app-office-form (success)="onOfficeSaved()" (cancelled)="closeCreateOfficeModal()" />
      }
    </app-modal>

    <app-modal title="Edit Office" [(visible)]="isEditOfficeModalVisible" width="Medium">
      @if (isEditOfficeModalVisible()) {
        <app-office-form
          [office]="selectedOffice()"
          (success)="onOfficeSaved()"
          (cancelled)="closeEditOfficeModal()"
        />
      }
    </app-modal>

    <app-modal title="Create Server" [(visible)]="isCreateServerModalVisible" width="Medium">
      @if (isCreateServerModalVisible()) {
        <app-server-form (success)="onServerSaved()" (cancelled)="closeCreateServerModal()" />
      }
    </app-modal>

    <app-modal title="Edit Server" [(visible)]="isEditServerModalVisible" width="Medium">
      @if (isEditServerModalVisible()) {
        <app-server-form
          [server]="selectedServer()"
          (success)="onServerSaved()"
          (cancelled)="closeEditServerModal()"
        />
      }
    </app-modal>

    <app-modal
      title="Delete Server?"
      [(visible)]="isDeleteServerModalVisible"
      width="Medium"
      height="Auto"
    >
      @if (isDeleteServerModalVisible()) {
        <div class="space-y-4">
          @if (isLoadingServerDetail()) {
            <div class="flex justify-center items-center py-8">
              <span class="loading loading-spinner loading-lg"></span>
            </div>
          } @else {
            <p>
              Are you sure you want to delete
              <span class="font-bold">{{ serverDetailToDelete()?.name }}</span
              >? This action cannot be undone.
            </p>

            @if (
              serverDetailToDelete()?.standards && serverDetailToDelete()!.standards.length > 0
            ) {
              <div class="alert alert-warning">
                <app-icon iconCode="warning" />
                <div>
                  <h4 class="font-semibold">Associated Standards</h4>
                  <p class="text-sm">
                    This server is associated with {{ serverDetailToDelete()!.standards.length }}
                    standard(s). These associations will be removed:
                  </p>
                </div>
              </div>
              <div class="bg-base-200 rounded-lg p-3 max-h-60 overflow-auto">
                <ul class="space-y-1">
                  @for (standard of serverDetailToDelete()!.standards; track standard.id) {
                    <li class="flex items-center gap-2">
                      <app-icon iconCode="folder" />
                      <span>{{ standard.name }}</span>
                    </li>
                  }
                </ul>
              </div>
            }

            <div class="flex gap-2 justify-end">
              <button
                type="button"
                class="btn btn-outline"
                [disabled]="isDeletingServer()"
                (click)="closeDeleteServerModal()"
              >
                Cancel
              </button>
              <button
                type="button"
                class="btn btn-error"
                [disabled]="isDeletingServer()"
                (click)="confirmDeleteServer()"
              >
                @if (isDeletingServer()) {
                  <span class="loading loading-spinner loading-sm"></span>
                }
                Delete
              </button>
            </div>
          }
        </div>
      }
    </app-modal>

    <app-modal
      title="Delete Office?"
      [(visible)]="isDeleteOfficeModalVisible"
      width="Medium"
      height="Auto"
    >
      @if (isDeleteOfficeModalVisible()) {
        <div class="space-y-4">
          @if (isLoadingOfficeDetail()) {
            <div class="flex justify-center items-center py-8">
              <span class="loading loading-spinner loading-lg"></span>
            </div>
          } @else {
            <p>
              Are you sure you want to delete
              <span class="font-bold">{{ officeDetailToDelete()?.name }}</span
              >? This action cannot be undone.
            </p>

            @if (officeDetailToDelete()?.servers && officeDetailToDelete()!.servers.length > 0) {
              <div class="alert alert-error">
                <app-icon iconCode="error" />
                <div>
                  <h4 class="font-semibold">Cannot Delete Office</h4>
                  <p class="text-sm">
                    This office has {{ officeDetailToDelete()!.servers.length }} associated
                    server(s). Please delete or reassign these servers first:
                  </p>
                </div>
              </div>
              <div class="bg-base-200 rounded-lg p-3 max-h-60 overflow-auto">
                <ul class="space-y-1">
                  @for (server of officeDetailToDelete()!.servers; track server.id) {
                    <li class="flex items-center gap-2">
                      <app-icon iconCode="dns" />
                      <span>{{ server.name }}</span>
                    </li>
                  }
                </ul>
              </div>
            }

            <div class="flex gap-2 justify-end">
              <button
                type="button"
                class="btn btn-outline"
                [disabled]="isDeletingOffice()"
                (click)="closeDeleteOfficeModal()"
              >
                Cancel
              </button>
              <button
                type="button"
                class="btn btn-error"
                [disabled]="isDeletingOffice() || hasAssociatedServers()"
                (click)="confirmDeleteOffice()"
              >
                @if (isDeletingOffice()) {
                  <span class="loading loading-spinner loading-sm"></span>
                }
                Delete
              </button>
            </div>
          }
        </div>
      }
    </app-modal>

    @if (isShowingTour()) {
      <app-tour-driver
        [config]="tourConfig"
        [autoPlay]="true"
        (destroyed)="isShowingTour.set(false)"
      />
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectFolderCreatorAdmin implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly standardService = inject(StandardService);
  private readonly officeService = inject(OfficeService);
  private readonly serverService = inject(ServerService);

  protected readonly isAdmin = signal(false);
  protected readonly isLoading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly standards = signal<StandardDetailViewModel[]>([]);
  protected readonly isCreateModalVisible = signal(false);
  protected readonly isStandardDetailModalVisible = signal(false);
  protected readonly selectedStandard = signal<StandardDetailViewModel | null>(null);
  protected readonly selectedTab = signal<'Standards' | 'Servers' | 'Offices'>('Standards');
  protected readonly isShowingTour = signal(false);

  protected readonly offices = signal<OfficeViewModel[]>([]);
  protected readonly isCreateOfficeModalVisible = signal(false);
  protected readonly isEditOfficeModalVisible = signal(false);
  protected readonly isDeleteOfficeModalVisible = signal(false);
  protected readonly selectedOffice = signal<OfficeDetailViewModel | null>(null);
  protected readonly officeToDelete = signal<OfficeViewModel | null>(null);
  protected readonly officeDetailToDelete = signal<OfficeDetailViewModel | null>(null);
  protected readonly isLoadingOfficeDetail = signal(false);
  protected readonly isDeletingOffice = signal(false);

  protected readonly servers = signal<ServerViewModel[]>([]);
  protected readonly isCreateServerModalVisible = signal(false);
  protected readonly isEditServerModalVisible = signal(false);
  protected readonly isDeleteServerModalVisible = signal(false);
  protected readonly selectedServer = signal<ServerDetailViewModel | null>(null);
  protected readonly serverToDelete = signal<ServerViewModel | null>(null);
  protected readonly serverDetailToDelete = signal<ServerDetailViewModel | null>(null);
  protected readonly isLoadingServerDetail = signal(false);
  protected readonly isDeletingServer = signal(false);
  protected readonly hasAssociatedServers = computed(() => {
    const detail = this.officeDetailToDelete();
    return detail ? (detail.servers?.length ?? 0) > 0 : false;
  });

  protected readonly tourConfig: TourConfig = {
    steps: [
      {
        popover: {
          title: 'Project Folder Creator Admin',
          description:
            'Welcome to the Project Folder Creator admin panel. Here you can manage standards, servers, and offices.',
        },
      },
      {
        element: '#standards-tab',
        popover: {
          title: 'Standards Tab',
          description:
            'Click this tab to view and manage folder creation standards. Standards define the folder structure and files that will be created for projects.',
        },
      },
      {
        element: '#servers-tab',
        popover: {
          title: 'Servers Tab',
          description:
            'Click this tab to manage the servers where project folders will be created. You can add, edit, or delete servers and assign standards to them.',
        },
      },
      {
        element: '#offices-tab',
        popover: {
          title: 'Offices Tab',
          description: 'Click this tab to manage office locations.',
        },
      },
      {
        element: '#refresh-button',
        popover: {
          title: 'Refresh Data',
          description:
            'Click this button to refresh all the data on the current page, ensuring you have the latest information.',
        },
      },
      {
        element: '#create-standard-button',
        popover: {
          title: 'Create New Standard',
          description: 'Click this button to create a new project folder creation standard.',
        },
      },
    ],
  };

  ngOnInit(): void {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('PROJECT_FOLDER_CREATOR_ADMIN'));
    });
    this.refresh();
  }

  protected refresh() {
    this.loadStandards();
    this.loadOffices();
    this.loadServers();
  }

  protected showTour() {
    this.isShowingTour.set(true);
  }

  protected loadStandards(): void {
    this.isLoading.set(true);
    this.standardService.getAll().subscribe({
      next: (standards) => {
        this.standards.set(standards);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
        this.errorMessage.set('Failed to load standards');
      },
    });
  }

  protected openCreateModal(): void {
    this.isCreateModalVisible.set(true);
  }

  protected closeCreateModal(): void {
    this.isCreateModalVisible.set(false);
  }

  protected viewStandard(standard: StandardDetailViewModel): void {
    this.selectedStandard.set(standard);
    this.isStandardDetailModalVisible.set(true);
  }

  protected onStandardCreated(): void {
    this.closeCreateModal();
    this.loadStandards();
  }

  protected standardDeleted(): void {
    this.loadStandards();
  }

  protected selectTab(tab: 'Standards' | 'Servers' | 'Offices'): void {
    this.selectedTab.set(tab);
  }

  protected loadOffices(): void {
    this.officeService.getAll().subscribe({
      next: (offices) => {
        this.setOffices(offices);
      },
      error: () => {
        this.setOffices([]);
      },
    });
  }

  protected loadServers(): void {
    this.serverService.getAll().subscribe({
      next: (servers) => {
        this.servers.set(servers);
      },
      error: () => {
        this.servers.set([]);
      },
    });
  }

  protected openCreateOfficeModal(): void {
    this.isCreateOfficeModalVisible.set(true);
  }

  protected closeCreateOfficeModal(): void {
    this.isCreateOfficeModalVisible.set(false);
  }

  protected openEditOfficeModal(office: OfficeViewModel): void {
    this.officeService.getById(office.id).subscribe({
      next: (detail) => {
        this.selectedOffice.set(detail);
        this.isEditOfficeModalVisible.set(true);
      },
    });
  }

  protected closeEditOfficeModal(): void {
    this.isEditOfficeModalVisible.set(false);
    this.selectedOffice.set(null);
  }

  protected onOfficeSaved(): void {
    this.closeCreateOfficeModal();
    this.closeEditOfficeModal();
    this.loadOffices();
  }

  protected setServers(servers: ServerViewModel[]): void {
    this.servers.set([...servers.sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''))]);
  }

  protected setOffices(items: OfficeViewModel[]): void {
    this.offices.set([...items.sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''))]);
  }

  protected openCreateServerModal(): void {
    this.isCreateServerModalVisible.set(true);
  }

  protected closeCreateServerModal(): void {
    this.isCreateServerModalVisible.set(false);
  }

  protected openEditServerModal(server: ServerViewModel): void {
    this.serverService.getById(server.id).subscribe({
      next: (detail) => {
        this.selectedServer.set(detail);
        this.isEditServerModalVisible.set(true);
      },
    });
  }

  protected closeEditServerModal(): void {
    this.isEditServerModalVisible.set(false);
    this.selectedServer.set(null);
  }

  protected onServerSaved(): void {
    this.closeCreateServerModal();
    this.closeEditServerModal();
    this.loadServers();
  }

  protected onServersUpdated(servers: ServerViewModel[]): void {
    const s = this.selectedStandard();
    if (!s) return;
    this.selectedStandard.set({ ...s, servers });
  }

  protected onStandardUpdated(std: StandardDetailViewModel): void {
    this.selectedStandard.set(std);
    const list = this.standards();
    const idx = list.findIndex((x) => x.id === std.id);
    if (idx >= 0) {
      const updated = [...list];
      updated[idx] = std;
      this.standards.set(updated);
    }
  }

  protected openDeleteServerModal(server: ServerViewModel): void {
    this.serverToDelete.set(server);
    this.isDeleteServerModalVisible.set(true);
    this.isLoadingServerDetail.set(true);
    this.serverService.getById(server.id).subscribe({
      next: (detail) => {
        this.serverDetailToDelete.set(detail);
        this.isLoadingServerDetail.set(false);
      },
      error: () => {
        this.isLoadingServerDetail.set(false);
      },
    });
  }

  protected closeDeleteServerModal(): void {
    this.isDeleteServerModalVisible.set(false);
    this.serverToDelete.set(null);
    this.serverDetailToDelete.set(null);
  }

  protected confirmDeleteServer(): void {
    const serverDetail = this.serverDetailToDelete();
    if (!serverDetail) return;

    this.isDeletingServer.set(true);

    const standards = serverDetail.standards || [];
    if (standards.length === 0) {
      this.deleteServer(serverDetail.id);
      return;
    }

    const removeRequests = standards.map((standard) =>
      this.serverService.removeStandard(serverDetail.id, standard.id),
    );

    forkJoin(removeRequests).subscribe({
      next: () => {
        this.deleteServer(serverDetail.id);
      },
      error: () => {
        this.isDeletingServer.set(false);
      },
    });
  }

  private deleteServer(serverId: number): void {
    this.serverService.delete(serverId).subscribe({
      next: () => {
        this.isDeletingServer.set(false);
        this.closeDeleteServerModal();
        this.loadServers();
      },
      error: () => {
        this.isDeletingServer.set(false);
      },
    });
  }

  protected openDeleteOfficeModal(office: OfficeViewModel): void {
    this.officeToDelete.set(office);
    this.isDeleteOfficeModalVisible.set(true);
    this.isLoadingOfficeDetail.set(true);
    this.officeService.getById(office.id).subscribe({
      next: (detail) => {
        this.officeDetailToDelete.set(detail);
        this.isLoadingOfficeDetail.set(false);
      },
      error: () => {
        this.isLoadingOfficeDetail.set(false);
      },
    });
  }

  protected closeDeleteOfficeModal(): void {
    this.isDeleteOfficeModalVisible.set(false);
    this.officeToDelete.set(null);
    this.officeDetailToDelete.set(null);
  }

  protected confirmDeleteOffice(): void {
    const officeDetail = this.officeDetailToDelete();
    if (!officeDetail || this.hasAssociatedServers()) return;

    this.isDeletingOffice.set(true);
    this.officeService.delete(officeDetail.id).subscribe({
      next: () => {
        this.isDeletingOffice.set(false);
        this.closeDeleteOfficeModal();
        this.loadOffices();
      },
      error: () => {
        this.isDeletingOffice.set(false);
      },
    });
  }
}
