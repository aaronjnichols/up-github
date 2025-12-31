import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ColDef, GridApi, GridReadyEvent, ICellRendererParams } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import {
  ButtonCellRenderer,
  ButtonCellRendererParams,
} from 'app/components/button/button-cell-renderer';
import { Modal } from 'app/components/modal/modal';
import { Table } from 'app/components/table/table';
import {
  IndexServerViewModel,
  ServerFolderExpandedViewModel,
  ServerViewModel,
} from 'app/modules/projectLocator/services/project-locator.service';
import { ServerFolderForm } from 'app/modules/projectLocator/views/admin/server-folder-form';

@Component({
  selector: 'app-server-folders-grid',
  imports: [FormsModule, Modal, ServerFolderForm, Table, Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (serverFolders().length === 0) {
      <p class="text-base-content-200">No server folders found</p>
    } @else {
      <div class="mb-4 flex justify-between">
        <input
          type="text"
          placeholder="Filter folders..."
          class="input-bordered input w-full"
          [(ngModel)]="filterText" />
        <app-button text="Add Server Folder" class="ml-2 shrink-0" (click)="openNewModal()" />
      </div>
      <app-table
        [rowData]="filteredFolders()"
        [columnDefs]="columnDefs()"
        [fullScreen]="true"
        (gridReadyEvent)="onGridReady($event)"
        class="flex h-full flex-auto flex-col" />
    }
    <app-modal title="Server Folder" [(visible)]="isEditModalVisible">
      @if (isEditModalVisible()) {
        <app-server-folder-form
          [serverFolder]="editingFolder()"
          [servers]="servers()"
          [indexServers]="indexServers()"
          (submitted)="onFormSave($event)"
          (cancelled)="onFormCancel()" />
      }
    </app-modal>
  `,
})
export class ServerFoldersGrid {
  readonly serverFolders = input<ServerFolderExpandedViewModel[]>([]);
  readonly servers = input.required<ServerViewModel[]>();
  readonly indexServers = input.required<IndexServerViewModel[]>();

  protected filterText = signal('');
  protected isEditModalVisible = signal(false);
  protected editingFolder = signal<ServerFolderExpandedViewModel | undefined>(undefined);
  private gridApi: GridApi | null = null;
  protected columnDefs = signal<ColDef<ServerFolderExpandedViewModel>[]>([
    { field: 'server.name', headerName: 'Server', headerTooltip: 'Server', minWidth: 150, flex: 1 },
    {
      field: 'absolutePath',
      headerName: 'Folder Path',
      headerTooltip: 'Folder Path',
      tooltipField: 'absolutePath',
      minWidth: 200,
      flex: 2,
    },
    {
      field: 'indexName',
      headerName: 'Index Name',
      headerTooltip: 'Index Name',
      minWidth: 100,
      flex: 1,
    },
    {
      field: 'pathAlias',
      headerName: 'Path Alias',
      headerTooltip: 'Path Alias',
      minWidth: 150,
      flex: 1,
    },
    {
      field: 'indexServer',
      headerName: 'Index Server',
      headerTooltip: 'Index Server',
      minWidth: 150,
      flex: 1,
      valueGetter: (params) => params.data?.indexServer?.name,
    },
    {
      field: 'lastScanStartedUtc',
      headerName: 'Last Scan Started',
      headerTooltip: 'Last Scan Started',
      minWidth: 150,
      flex: 1.5,
      valueFormatter: (params) =>
        params.value ? new Date(params.value).toLocaleDateString() : '-',
    },
    {
      field: 'lastScanFinishedUtc',
      headerName: 'Last Scan Finished',
      headerTooltip: 'Last Scan Finished',
      minWidth: 150,
      flex: 1.5,
      valueFormatter: (params) =>
        params.value ? new Date(params.value).toLocaleDateString() : '-',
    },
    {
      field: 'minutesBetweenScans',
      headerName: 'Scan Interval',
      headerTooltip: 'Scan Interval',
      minWidth: 100,
      flex: 1,
      valueFormatter: (params) => `${params.value} min`,
    },
    {
      field: 'isEnabled',
      headerName: 'Status',
      headerTooltip: 'Status',
      minWidth: 120,
      flex: 1,
      cellRenderer: (params: ICellRendererParams<ServerFolderExpandedViewModel>) =>
        params.value
          ? '<span class="badge badge-success">Enabled</span>'
          : '<span class="badge badge-error">Disabled</span>',
    },
    {
      headerName: '',
      pinned: 'right',
      width: 80,
      filter: false,
      resizable: false,
      cellRenderer: ButtonCellRenderer<ServerFolderExpandedViewModel>,
      cellRendererParams: {
        text: 'Edit',
        classes: 'btn-sm',
        color: 'Primary',
        onClick: (data) => this.onEditClick(data),
      } as ButtonCellRendererParams<ServerFolderExpandedViewModel>,
      cellStyle: {
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
      },
    },
  ]);

  protected onGridReady(gridReadyEvent: GridReadyEvent): void {
    this.gridApi = gridReadyEvent.api;
  }

  protected filteredFolders = computed(() => {
    const filter = this.filterText().toLowerCase();
    let filtered = this.serverFolders();
    if (filter) {
      filtered = filtered.filter(
        (folder) =>
          folder.absolutePath?.toLowerCase().includes(filter) ||
          folder.indexName?.toLowerCase().includes(filter) ||
          folder.pathAlias?.toLowerCase().includes(filter) ||
          folder.indexServer?.name?.toLowerCase().includes(filter) ||
          (folder.isEnabled ? 'enabled' : 'disabled').includes(filter),
      );
    }
    return filtered;
  });

  protected openNewModal(): void {
    this.editingFolder.set({} as ServerFolderExpandedViewModel);
    this.isEditModalVisible.set(true);
  }

  protected onEditClick(folder: ServerFolderExpandedViewModel): void {
    this.editingFolder.set(folder);
    this.isEditModalVisible.set(true);
  }

  protected onFormSave(serverFolder: ServerFolderExpandedViewModel): void {
    this.isEditModalVisible.set(false);
    const matchingServerFolder = this.serverFolders().find((f) => f.id === serverFolder.id);

    if (matchingServerFolder) {
      Object.assign(matchingServerFolder, serverFolder);
      this.gridApi?.applyTransaction({
        update: [matchingServerFolder],
      });
    } else {
      this.gridApi?.applyTransaction({
        add: [serverFolder],
      });
    }
  }

  protected onFormCancel(): void {
    this.isEditModalVisible.set(false);
    this.editingFolder.set(undefined);
  }
}
