import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { ColDef, GridOptions, ValueFormatterParams } from 'ag-grid-enterprise';
import { Table } from 'app/components/table/table';
import { OutstandingArService } from '../../services/outstanding-ar-service';
import { ProjectReviewService } from '../../services/project-review-service';
import { Store } from '../../services/store';
import { ARCollectionItem } from '../../viewmodels/arCollectionItem';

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
  private readonly outstandingARService = inject(OutstandingArService);
  private readonly currencyPipe = inject(CurrencyPipe);
  private readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);
  private readonly isActive = toSignal(this.route.url, { initialValue: [] });

  protected readonly rowData = signal<ARCollectionItem[]>([]);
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

  protected readonly columnDefs: ColDef<ARCollectionItem>[] = [
    {
      headerName: 'Project Name',
      field: 'projectName',
      enableRowGroup: true,
    },
    {
      headerName: 'Task Name',
      field: 'taskName',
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
      headerName: 'Project Org',
      field: 'projectOrg',
      enableRowGroup: true,
    },
    {
      headerName: 'Client ID',
      field: 'clientId',
      enableRowGroup: true,
    },
    {
      headerName: 'Client Name',
      field: 'clientName',
      enableRowGroup: true,
    },
    {
      headerName: 'Description 1',
      field: 'description1',
      enableRowGroup: true,
    },
    {
      headerName: 'Description 2',
      field: 'description2',
      enableRowGroup: true,
    },
    {
      headerName: 'Invoice',
      field: 'invoice',
      enableRowGroup: true,
    },
    {
      headerName: 'Trans Date',
      field: 'transDate',
      enableRowGroup: true,
    },
    {
      headerName: 'Account',
      field: 'account',
      enableRowGroup: true,
    },
    {
      headerName: 'Amount',
      field: 'amount',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Company',
      field: 'company',
      enableRowGroup: true,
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
    this.outstandingARService
      .getARCollections(this.projectReviewService.getEmployeeNumber()!)
      .subscribe((data) => {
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
