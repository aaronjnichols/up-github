import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Modal } from 'app/components/modal/modal';
import { ServerViewModel } from 'app/modules/projectLocator/services/project-locator.service';
import { ServerForm } from 'app/modules/projectLocator/views/admin/server-form';

@Component({
  selector: 'app-servers-grid',
  imports: [Button, Card, CommonModule, FormsModule, Modal, ServerForm],
  template: `
    @if (servers().length === 0) {
      <p class="text-base-content/60">No servers found</p>
    } @else {
      <div class="flex h-full flex-col space-y-4">
        <div class="flex gap-x-2">
          <input
            type="text"
            placeholder="Filter by server name..."
            class="input-bordered input w-full"
            [(ngModel)]="filterText" />
          <app-button (click)="openNewModal()" text="Add Server" class="shrink-0" />
        </div>
        @if (filteredServers().length === 0) {
          <p class="text-base-content/60">No servers match your filter</p>
        } @else {
          <div class="flex flex-auto flex-col overflow-y-auto">
            <div class="grid auto-rows-max grid-cols-1 gap-4 md:grid-cols-1 lg:grid-cols-2">
              @for (server of filteredServers(); track server.id) {
                <app-card classes="flex h-full flex-col">
                  <div class="flex flex-1 flex-col">
                    <div class="flex justify-between">
                      <h2 class="card-title text-lg">{{ server.name }}</h2>
                      <app-button (click)="openEditModal(server)" text="Edit" size="ExtraSmall" />
                    </div>
                    @if (server.description) {
                      <span class="text-sm text-base-content/70">{{ server.description }}</span>
                    }
                    <div class="divider my-px"></div>
                    @if (server.serverFolders && server.serverFolders.length > 0) {
                      <div class="mb-3 flex flex-1 flex-col overflow-hidden">
                        <div
                          class="mt-2 flex-1 overflow-x-auto overflow-y-auto border border-base-300 bg-base-100">
                          <table class="table table-zebra table-sm whitespace-nowrap">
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
                                  <td class="font-mono text-xs">{{ folder.absolutePath }}</td>
                                  <td class="font-mono text-xs">{{ folder.pathAlias }}</td>
                                </tr>
                              }
                            </tbody>
                          </table>
                        </div>
                      </div>
                    } @else {
                      <div class="mb-3 flex-1 text-sm text-base-content/60">No folders</div>
                    }
                    <div class="divider my-2"></div>
                    <div class="flex items-center gap-1 text-sm">
                      <span class="text-base-content/60">Modified By:</span>
                      <span class="font-semibold">{{ server.modifiedBy }}</span>
                      <div class="text-xs text-base-content/50">
                        {{ server.modifiedUtc | date: 'short' }}
                      </div>
                    </div>
                  </div>
                </app-card>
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
            (cancelled)="onFormCancel()" />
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
