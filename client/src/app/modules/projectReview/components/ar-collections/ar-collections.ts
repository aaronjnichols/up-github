import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ColDef, GridOptions, ValueFormatterParams } from 'ag-grid-enterprise';
import { Table } from 'app/components/table/table';
import { ProjectReviewService } from '../../services/project-review-service';
import { OutstandingARItem } from '../../viewmodels/outstanding-ar';

@Component({
  selector: 'app-ar-collections',
  imports: [Table],
  providers: [CurrencyPipe],
  template: `
    <app-table
      class="h-full w-full"
      [rowData]="rowData()!"
      [columnDefs]="columnDefs"
      [fullScreen]="true"
      [gridOptions]="gridOptions" />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ArCollections {
  private readonly projectReviewService = inject(ProjectReviewService);
  private readonly currencyPipe = inject(CurrencyPipe);
  protected readonly rowData = this.projectReviewService.arAlerts.value;

  protected readonly columnDefs: ColDef<OutstandingARItem>[] = [
    {
      headerName: 'Project Manager',
      field: 'projectManager',
      enableRowGroup: true,
    },
    {
      headerName: 'Project',
      field: 'project',
      enableRowGroup: true,
    },
    {
      headerName: 'Project Name',
      field: 'projectName',
      enableRowGroup: true,
    },
    {
      headerName: 'Client',
      field: 'clientName',
      enableRowGroup: true,
    },
    {
      headerName: 'Invoice',
      field: 'invoiceNumber',
      enableRowGroup: true,
    },
    {
      headerName: 'Date',
      field: 'invoiceDate',
      enableRowGroup: true,
    },
    {
      headerName: 'Amount',
      field: 'invoiceBalance',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Days Old',
      field: 'daysOld',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'avg',
    },
  ];

  gridOptions: GridOptions = {
    groupDefaultExpanded: 1,
    groupDisplayType: 'multipleColumns',
    animateRows: true,
    sideBar: true,
    grandTotalRow: 'bottom',
    statusBar: {
      statusPanels: [
        { statusPanel: 'agTotalAndFilteredRowCountComponent', align: 'left' },
        { statusPanel: 'agAggregationComponent', align: 'right' },
      ],
    },
    getRowId: (params) => {
      return String(params.data?.project + params.data?.task + params.data?.invoiceNumber);
    },
    rowDragManaged: true,
    enableGroupEdit: true,
    rowDragEntireRow: true,
    suppressMoveWhenRowDragging: true,
  };

  private formatCurrency(value: number | null | undefined): string {
    if (value == null) {
      return '';
    }
    return this.currencyPipe.transform(value, 'USD', 'symbol', '1.2-2') ?? '';
  }
}
