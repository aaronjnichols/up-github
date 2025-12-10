import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { ServerViewModel } from 'app/modules/projectLocator/services/project-locator.service';
import { ServerForm } from 'app/modules/projectLocator/views/admin/server-form';

@Component({
  selector: 'app-servers-grid',
  imports: [Button, CommonModule, FormsModule, Modal, ServerForm],
  template: `
    @if (servers().length === 0) {
      <p class="text-base-content/60">No servers found</p>
    } @else {
      <div class="flex flex-col space-y-4 h-full">
        <div class="flex gap-x-2">
          <input
            type="text"
            placeholder="Filter by server name..."
            class="input input-bordered w-full"
            [(ngModel)]="filterText"
          />
          <app-button (click)="openNewModal()" text="Add Server" class="shrink-0" />
        </div>
        @if (filteredServers().length === 0) {
          <p class="text-base-content/60">No servers match your filter</p>
        } @else {
          <div class="flex flex-col flex-auto overflow-y-auto">
            <div class="grid grid-cols-1 gap-4 md:grid-cols-1 lg:grid-cols-2 auto-rows-max">
              @for (server of filteredServers(); track server.id) {
                <div class="card bg-base-200 border border-base-300 shadow-sm h-full flex flex-col">
                  <div class="card-body flex flex-col flex-1">
                    <div class="flex justify-between">
                      <h2 class="card-title text-lg">{{ server.name }}</h2>
                      <app-button (click)="openEditModal(server)" text="Edit" size="ExtraSmall" />
                    </div>
                    @if (server.description) {
                      <span class="text-sm text-base-content/70">{{ server.description }}</span>
                    }
                    <div class="divider my-px"></div>
                    @if (server.serverFolders && server.serverFolders.length > 0) {
                      <div class="flex flex-1 flex-col mb-3 overflow-hidden">
                        <div
                          class="mt-2 flex-1 border border-base-300 bg-base-100 overflow-x-auto overflow-y-auto"
                        >
                          <table class="table table-sm table-zebra whitespace-nowrap">
                            <thead class="sticky top-0 bg-base-100">
                              <tr>
                                <th class="text-xs">Index Server</th>
                                <th class="text-xs">Absolute Path</th>
                                <th class="text-xs">Path Alias</th>
                              </tr>
                            </thead>
                            <tbody>
                              @for (folder of server.serverFolders; track folder.id) {
                                <tr class="hover">
                                  <td class="text-xs">{{ folder.indexServer?.name }}</td>
                                  <td class="text-xs font-mono">{{ folder.absolutePath }}</td>
                                  <td class="text-xs font-mono">{{ folder.pathAlias }}</td>
                                </tr>
                              }
                            </tbody>
                          </table>
                        </div>
                      </div>
                    } @else {
                      <div class="flex-1 text-sm text-base-content/60 mb-3">No folders</div>
                    }
                    <div class="divider my-2"></div>
                    <div class="flex gap-1 text-sm items-center">
                      <span class="text-base-content/60">Modified By:</span>
                      <span class="font-semibold">{{ server.modifiedBy }}</span>
                      <div class="text-xs text-base-content/50">
                        {{ server.modifiedUtc | date: 'short' }}
                      </div>
                    </div>
                  </div>
                </div>
              }
            </div>
          </div>
        }
      </div>
      <app-modal title="Server" [(visible)]="isEditModalVisible">
        @if (isEditModalVisible()) {
          <app-server-form
            [server]="editingServer()!"
            (submitted)="onFormSave($event)"
            (cancelled)="onFormCancel()"
          />
        }
      </app-modal>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServersGrid {
  readonly servers = input<ServerViewModel[]>([]);

  protected readonly cachedServers = signal<ServerViewModel[]>([]);
  protected readonly filterText = signal('');
  protected readonly filteredServers = computed(() => {
    const filter = this.filterText().toLowerCase();
    return this.cachedServers().filter((server) => server.name.toLowerCase().includes(filter));
  });
  protected isEditModalVisible = signal(false);
  protected editingServer = signal<ServerViewModel | null>(null);

  constructor() {
    effect(() => {
      this.cachedServers.set(this.servers());
    });
  }

  protected openNewModal() {
    this.editingServer.set({} as ServerViewModel);
    this.isEditModalVisible.set(true);
  }

  protected openEditModal(server: ServerViewModel) {
    this.editingServer.set({ ...server });
    this.isEditModalVisible.set(true);
  }

  protected onFormSave(server: ServerViewModel) {
    this.isEditModalVisible.set(false);
    this.editingServer.set(null);

    const existingServer = this.cachedServers().find((s) => s.id === server.id);
    if (existingServer) {
      Object.assign(existingServer, server);
    } else {
      this.cachedServers.set([...this.cachedServers(), server]);
    }
  }

  protected onFormCancel() {
    this.isEditModalVisible.set(false);
    this.editingServer.set(null);
  }
}
