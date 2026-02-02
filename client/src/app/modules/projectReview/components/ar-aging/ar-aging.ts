import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { ColDef, GridOptions, ValueFormatterParams, ValueGetterParams } from 'ag-grid-enterprise';
import { Table } from 'app/components/table/table';
import { OutstandingArService } from '../../services/outstanding-ar-service';
import { ProjectReviewService } from '../../services/project-review-service';
import { Store } from '../../services/store';
import { ARAgingItem } from '../../viewmodels/arAgingItem';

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
  protected readonly projectReviewService = inject(ProjectReviewService);
  private readonly outstandingARService = inject(OutstandingArService);
  private readonly currencyPipe = inject(CurrencyPipe);
  private readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);
  private readonly isActive = toSignal(this.route.url, { initialValue: [] });

  rowData = signal<ARAgingItem[]>([]);
  private readonly hasLoadedData = signal(false);

  constructor() {
    effect(() => {
      const active = this.isActive();
      const shouldReload = this.store.shouldReloadData();
      const hasLoaded = this.hasLoadedData();

      if (active.length > 0 && (shouldReload || !hasLoaded)) {
        this.loadData();
      }
    });
  }

  protected readonly columnDefs: ColDef<ARAgingItem>[] = [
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
      field: 'current',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: '31-60',
      field: 'ar31To60',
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
      field: 'ar90Plus',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Total AR',
      valueGetter: (params: ValueGetterParams<ARAgingItem>) => {
        const total =
          (params.data?.ar31To60 ?? 0) +
          (params.data?.ar61To90 ?? 0) +
          (params.data?.ar90Plus ?? 0);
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
    animateRows: false,
    sideBar: true,
    grandTotalRow: 'bottom',
    suppressAnimationFrame: true,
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

  private loadData(): void {
    const employeeNumber = this.projectReviewService.getEmployeeNumber();
    this.outstandingARService.getARAging(employeeNumber).subscribe((data) => {
      this.rowData.set(data);
      this.hasLoadedData.set(true);
      this.store.markDataAsLoaded();
    });
  }

  private formatCurrency(value: number | null | undefined): string {
    if (value == null) {
      return '';
    }
    return this.currencyPipe.transform(value, 'USD', 'symbol', '1.2-2') ?? '';
  }
}
