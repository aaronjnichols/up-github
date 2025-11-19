import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ColDef, GridApi, GridReadyEvent, ICellRendererParams } from 'ag-grid-community';
import { Button } from '../../../components/button/button';
import {
  ButtonCellRenderer,
  ButtonCellRendererParams,
} from '../../../components/button/button-cell-renderer';
import { Modal } from '../../../components/modal/modal';
import { Table } from '../../../components/table/table';
import {
  IndexServerExpandedViewModel,
  IndexServerViewModel,
} from '../../services/project-locator.service';
import { IndexServerEditForm } from './index-server-edit-form';

@Component({
  selector: 'app-index-servers-grid',
  host: { class: 'flex flex-auto flex-col h-full' },
  imports: [CommonModule, FormsModule, IndexServerEditForm, Modal, Table, Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (indexServers().length === 0) {
      <p class="text-base-content-200">No index servers found</p>
    } @else {
      <div class="flex justify-between mb-4">
        <input
          type="text"
          placeholder="Filter folders..."
          class="input input-bordered w-full"
          [(ngModel)]="filterText"
          (input)="onFilterTextBoxChanged()"
        />
        <app-button
          text="Add Index Server"
          class="shrink-0 ml-2"
          (click)="openNewModal()"
        ></app-button>
      </div>
      <app-table
        [rowData]="indexServers()"
        [columnDefs]="columnDefs()"
        [fullScreen]="true"
        (gridReadyEvent)="onGridReady($event)"
        class="flex flex-auto flex-col h-full"
      />
      <app-modal [(visible)]="editFormOpen" title="Index Server">
        @if (editFormOpen()) {
          <app-index-server-edit-form
            [server]="currentEditingServer()"
            (submitted)="saveChanges($event)"
            (cancelled)="editFormOpen.set(false)"
          />
        }
      </app-modal>
    }
  `,
})
export class IndexServersGrid {
  readonly indexServers = input<IndexServerExpandedViewModel[]>([]);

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

  protected saveChanges(indexServer: IndexServerViewModel): void {
    this.editFormOpen.set(false);
    this.updateGrid(indexServer);
  }

  private updateGrid(indexServer: IndexServerViewModel): void {
    const existingIndexServers: IndexServerExpandedViewModel[] = [];
    this.gridApi?.forEachNode((node) => existingIndexServers.push(node.data!));
    const matchingIndexServer = existingIndexServers.find((x) => x.id === indexServer.id);

    if (matchingIndexServer) {
      Object.assign(matchingIndexServer, indexServer);
      this.gridApi?.applyTransaction({
        update: [matchingIndexServer],
      });
    } else {
      this.gridApi?.applyTransaction({
        add: [indexServer as IndexServerExpandedViewModel],
      });
      existingIndexServers.push(indexServer as IndexServerExpandedViewModel);
    }
  }
}
