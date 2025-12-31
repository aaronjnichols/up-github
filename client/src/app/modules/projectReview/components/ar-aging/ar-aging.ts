import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ColDef, GridOptions, ValueFormatterParams, ValueGetterParams } from 'ag-grid-enterprise';
import { Table } from 'app/components/table/table';
import { ProjectReviewService } from '../../services/project-review-service';
import { OutstandingARItem } from '../../viewmodels/outstanding-ar';

@Component({
  selector: 'app-ar-aging',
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
export class ArAging {
  private readonly projectReviewService = inject(ProjectReviewService);
  private readonly currencyPipe = inject(CurrencyPipe);

  rowData = this.projectReviewService.arAlerts.value;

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
      headerName: 'Current Balance',
      field: 'invoiceBalance',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: '31-60',
      valueGetter: (params: ValueGetterParams<OutstandingARItem>) => {
        const total =
          (params.data?.ar30Less ?? 0) +
          (params.data?.ar31To45 ?? 0) +
          (params.data?.ar46To60 ?? 0);
        return total;
      },
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: '61-90',
      field: 'ar61To90',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: '90+',
      valueGetter: (params: ValueGetterParams<OutstandingARItem>) => {
        const total = (params.data?.ar91To120 ?? 0) + (params.data?.ar120Plus ?? 0);
        return total;
      },
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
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
