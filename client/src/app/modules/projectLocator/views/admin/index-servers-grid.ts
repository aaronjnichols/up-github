import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ColDef, GridApi, GridReadyEvent, ICellRendererParams } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import {
  ButtonCellRenderer,
  ButtonCellRendererParams,
} from 'app/components/button/button-cell-renderer';
import { Modal } from 'app/components/modal/modal';
import { Table } from 'app/components/table/table';
import { AdminService } from 'app/modules/projectLocator/services/admin.service';
import {
  IndexServerExpandedViewModel,
  IndexServerViewModel,
} from 'app/modules/projectLocator/services/project-locator.service';
import { IndexServerEditForm } from 'app/modules/projectLocator/views/admin/index-server-edit-form';

@Component({
  selector: 'app-index-servers-grid',
  host: { class: 'flex flex-auto flex-col h-full' },
  imports: [FormsModule, IndexServerEditForm, Modal, Table, Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mb-4 flex justify-between">
      <input
        type="text"
        placeholder="Filter folders..."
        class="input-bordered input w-full"
        [(ngModel)]="filterText"
        (input)="onFilterTextBoxChanged()" />
      <app-button
        text="Add Index Server"
        class="ml-2 shrink-0"
        (click)="openNewModal()"></app-button>
    </div>
    @if (indexServers().length === 0) {
      <div
        class="flex flex-1 items-center justify-center rounded-lg border border-dashed border-base-300 p-12">
        <p class="text-base-content/60">No index servers found.</p>
      </div>
    } @else {
      <app-table
        [rowData]="indexServers()"
        [columnDefs]="columnDefs()"
        [fullScreen]="true"
        (gridReadyEvent)="onGridReady($event)"
        class="flex h-full flex-auto flex-col" />
    }
    <app-modal [(visible)]="editFormOpen" title="Index Server">
      @if (editFormOpen()) {
        <app-index-server-edit-form
          [server]="currentEditingServer()"
          (submitted)="saveChanges()"
          (cancelled)="editFormOpen.set(false)" />
      }
    </app-modal>
  `,
})
export class IndexServersGrid {
  protected readonly adminService = inject(AdminService);
  readonly indexServers = this.adminService.indexServers;

  private gridApi: GridApi<IndexServerExpandedViewModel> | null = null;

  protected filterText = signal('');
  protected readonly editFormOpen = signal(false);
  protected readonly currentEditingServer = signal<IndexServerViewModel | null>(null);

  protected readonly columnDefs = signal<ColDef<IndexServerExpandedViewModel>[]>([
    { field: 'name', headerName: 'Name', flex: 1 },
    { field: 'description', headerName: 'Description', flex: 2 },
    { field: 'url', headerName: 'URL', flex: 2 },
    {
      field: 'isEnabled',
      headerName: 'Status',
      flex: 1,
      cellRenderer: (params: ICellRendererParams<IndexServerExpandedViewModel>) =>
        params.value
          ? '<span class="badge badge-success">Enabled</span>'
          : '<span class="badge badge-error">Disabled</span>',
    },
    { field: 'modifiedBy', headerName: 'Modified By', flex: 1 },
    {
      headerName: '',
      filter: false,
      width: 80,
      resizable: false,
      pinned: 'right',
      cellRenderer: ButtonCellRenderer<IndexServerExpandedViewModel>,
      cellRendererParams: {
        text: 'Edit',
        classes: 'btn-sm',
        color: 'Primary',
        onClick: (data) => this.openEditModal(data),
      } as ButtonCellRendererParams<IndexServerExpandedViewModel>,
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

  protected onFilterTextBoxChanged(): void {
    this.gridApi?.setGridOption('quickFilterText', this.filterText());
  }

  protected openNewModal(): void {
    this.currentEditingServer.set({} as IndexServerViewModel);
    this.editFormOpen.set(true);
  }

  protected openEditModal(server: IndexServerViewModel): void {
    this.currentEditingServer.set(server);
    this.editFormOpen.set(true);
  }

  protected saveChanges(): void {
    this.editFormOpen.set(false);
    this.adminService.saveIndexServer();
  }
}
