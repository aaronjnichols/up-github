import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { ColDef, GridOptions, ValueFormatterParams } from 'ag-grid-enterprise';
import { Table } from 'app/components/table/table';
import { ProjectReviewService } from '../../services/project-review-service';
import { Store } from '../../services/store';
import { Project } from '../../viewmodels/project';

type ViewState = 'Active' | 'Inactive' | 'Budget Warning' | 'Missing Work Orders';

@Component({
  selector: 'app-project-review-projects',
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
export class Projects {
  private readonly projectReviewService = inject(ProjectReviewService);
  private readonly currencyPipe = inject(CurrencyPipe);
  private readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);
  private readonly isActive = toSignal(this.route.url, { initialValue: [] });

  viewState = input<ViewState>('Active');

  protected readonly rowData = signal<Project[]>([]);
  protected readonly projectsData = signal<Project[]>([]);
  private readonly hasLoadedData = signal(false);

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
      return String(params.data?.projectNumber + '-' + params.data?.taskNumber);
    },
    rowDragManaged: true,
    enableGroupEdit: true,
    rowDragEntireRow: true,
    suppressMoveWhenRowDragging: true,
  };

  protected readonly columnDefs: ColDef<Project>[] = [
    {
      headerName: 'Project',
      field: 'projectNumber',
      enableRowGroup: true,
    },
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
      headerName: 'Task Manager',
      valueGetter: (params) =>
        params.data?.taskManager == undefined
          ? ''
          : `${params.data?.taskManagerFirstName} ${params.data?.taskManagerLastName}`,
      enableRowGroup: true,
    },
    {
      headerName: 'Status',
      field: 'status',
      enableRowGroup: true,
    },
    {
      headerName: 'Fee Type',
      field: 'feeType',
      enableRowGroup: true,
    },
    {
      headerName: 'Task Contract',
      field: 'fee',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Task Spent',
      field: 'budgetSpent',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      cellStyle: (params) => {
        const percentUsed = params.data?.percentBudgetUsed;
        if (percentUsed != null) {
          if (percentUsed >= 80 && percentUsed < 100) {
            return { backgroundColor: '#ca8a04' };
          }
          if (percentUsed >= 100) {
            return { backgroundColor: '#f87171' };
          }
        }
        return undefined;
      },
      enableRowGroup: true,
      aggFunc: 'sum',
    },
    {
      headerName: '% Budget',
      field: 'percentBudgetUsed',
      enableRowGroup: true,
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number' || Number.isNaN(params.value)) return '';
        return `${params.value.toFixed(2)}%`;
      },
      cellStyle: (params) => {
        if (typeof params.value !== 'number') return undefined;
        if (params.value >= 80 && params.value < 100) {
          return { backgroundColor: '#ca8a04' };
        }
        if (params.value >= 100) {
          return { backgroundColor: '#f87171' };
        }
        return undefined;
      },
      aggFunc: 'avg',
    },
    {
      headerName: 'Total Contract',
      field: 'totalContractAmount',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Total Spent',
      field: 'totalBudgetSpent',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      cellStyle: (params) => {
        const spent = params.data?.totalBudgetSpent;
        const contract = params.data?.totalContractAmount;
        if (spent != null && contract != null && contract > 0) {
          const totalPercentSpent = (spent / contract) * 100;
          if (totalPercentSpent >= 80 && totalPercentSpent < 100) {
            return { backgroundColor: '#ca8a04' };
          }
          if (totalPercentSpent >= 100) {
            return { backgroundColor: '#f87171' };
          }
        }
        return undefined;
      },
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Total Remaining',
      field: 'totalBudgetRemaining',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Client',
      field: 'clientName',
      enableRowGroup: true,
      enableValue: true,
    },
    {
      headerName: 'Primary Contact',
      valueGetter: (params) =>
        params.data?.primaryContactFirstName == undefined
          ? ''
          : `${params.data?.primaryContactFirstName} ${params.data?.primaryContactLastName}`,
      enableRowGroup: true,
      enableValue: true,
    },
    {
      headerName: 'Stage',
      field: 'stage',
      enableRowGroup: true,
      enableValue: true,
    },
    {
      headerName: 'Billed',
      field: 'billedJTD',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Unbilled',
      field: 'unbilledJTD',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Received',
      field: 'recdJTD',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Revenue',
      field: 'revJTD',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'A/R',
      field: 'arJTD',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      aggFunc: 'sum',
    },
  ];

  constructor() {
    effect(() => {
      switch (this.viewState()) {
        case 'Active':
          this.rowData.set(this.projectsData().filter((x) => x.status == 'Active'));
          break;
        case 'Inactive':
          this.rowData.set(this.projectsData().filter((x) => x.status == 'Inactive'));
          break;
        case 'Budget Warning':
          this.rowData.set(
            this.projectsData().filter((x) => x.status == 'Active' && x.percentBudgetUsed >= 80),
          );
          break;
        case 'Missing Work Orders':
          this.rowData.set(
            this.projectsData().filter(
              (x) => x.status == 'Inactive' && x.statusReason == 'No Work Order',
            ),
          );
          break;
        default:
          this.rowData.set(this.projectsData().filter((x) => x.status == 'Active'));
          break;
      }
    });

    effect(() => {
      const active = this.isActive();
      const shouldReload = this.store.shouldReloadData();
      const hasLoaded = this.hasLoadedData();

      if (active!.length > 0 && (shouldReload || !hasLoaded)) {
        this.loadData();
      }
    });
  }

  private loadData(): void {
    const employeeNumber = this.store.getEmployeeNumber();

    if (employeeNumber && employeeNumber.length === 5) {
      this.projectReviewService.getProjectsForProjectManager(employeeNumber).subscribe((data) => {
        this.projectsData.set(data);
        this.hasLoadedData.set(true);
        this.store.markDataAsLoaded();
      });
    } else {
      this.projectReviewService.getCurrentUserEmployeeNumber().subscribe((empNumber) => {
        this.projectReviewService.getProjectsForProjectManager(empNumber).subscribe((data) => {
          this.projectsData.set(data);
          this.hasLoadedData.set(true);
          this.store.markDataAsLoaded();
        });
      });
    }
  }

  private formatCurrency(value: number | null | undefined): string {
    if (value == null) {
      return '';
    }
    return this.currencyPipe.transform(value, 'USD', 'symbol', '1.2-2') ?? '';
  }
}
