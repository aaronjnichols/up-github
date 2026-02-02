import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { ColDef, GridOptions, ValueFormatterParams } from 'ag-grid-enterprise';
import { Table } from 'app/components/table/table';
import { ChargeabilityService } from '../../services/chargeability-service';
import { ProjectReviewService } from '../../services/project-review-service';
import { Store } from '../../services/store';
import { ChargeabilityDailySummaryResult } from '../../viewmodels/chargeabilityDailySummaryResult';
import { ChargeabilityWeekSummaryGrouped } from '../../viewmodels/chargeabilityWeekSummaryGrouped';

type ViewState = 'Summary' | 'Details';

@Component({
  selector: 'app-chargeability',
  imports: [Table],
  providers: [CurrencyPipe],
  template: `
    @if (viewState() === 'Summary') {
      <app-table
        class="h-full w-full"
        [rowData]="chargeabilityWeeklyData()"
        [columnDefs]="weeklySummaryColumnDefs"
        [fullScreen]="true"
        [gridOptions]="summaryGridOptions" />
    }

    @if (viewState() === 'Details') {
      <app-table
        class="h-full w-full"
        [rowData]="chargeabilityDailyData()"
        [columnDefs]="dailySummaryColumnDefs"
        [fullScreen]="true"
        [gridOptions]="detailGridOptions" />
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Chargeability {
  private readonly chargeabilityService = inject(ChargeabilityService);
  private readonly projectReviewService = inject(ProjectReviewService);
  private readonly currencyPipe = inject(CurrencyPipe);
  private readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);
  private readonly isActive = toSignal(this.route.url, { initialValue: [] });

  viewState = input<ViewState>('Summary');

  protected readonly chargeabilityWeeklyData = signal<ChargeabilityWeekSummaryGrouped[]>([]);
  protected readonly chargeabilityDailyData = signal<ChargeabilityDailySummaryResult[]>([]);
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

  summaryGridOptions: GridOptions = {
    groupDefaultExpanded: 1,
    groupDisplayType: 'multipleColumns',
    animateRows: false,
    sideBar: true,
    suppressAggFuncInHeader: true,
    suppressAnimationFrame: true,
    statusBar: {
      statusPanels: [
        { statusPanel: 'agTotalAndFilteredRowCountComponent', align: 'left' },
        { statusPanel: 'agAggregationComponent', align: 'right' },
      ],
    },
    rowDragManaged: true,
    enableGroupEdit: true,
    rowDragEntireRow: true,
    suppressMoveWhenRowDragging: true,
  };

  detailGridOptions: GridOptions = {
    groupDefaultExpanded: 1,
    groupDisplayType: 'multipleColumns',
    animateRows: false,
    sideBar: true,
    suppressAggFuncInHeader: true,
    suppressAnimationFrame: true,
    statusBar: {
      statusPanels: [
        { statusPanel: 'agTotalAndFilteredRowCountComponent', align: 'left' },
        { statusPanel: 'agAggregationComponent', align: 'right' },
      ],
    },
    rowDragManaged: true,
    enableGroupEdit: true,
    rowDragEntireRow: true,
    suppressMoveWhenRowDragging: true,
    getRowStyle: (params) => {
      if (params.data?.chargeType == 'P') {
        return { backgroundColor: '#ca8a04', color: '#fef9c3' };
      }
      if (params.data?.chargeType == 'H') {
        return { backgroundColor: '#ef4444', color: '#fee2e2' };
      } else {
        return { backgroundColor: '#262626', color: '#e5e7eb' };
      }
    },
  };

  protected readonly dailySummaryColumnDefs: ColDef<ChargeabilityDailySummaryResult>[] = [
    {
      headerName: 'Employee',
      valueGetter: (params) =>
        params.data?.firstName == undefined
          ? ''
          : `${params.data?.firstName} ${params.data?.lastName}`,
      enableRowGroup: true,
    },
    {
      headerName: 'Target Ratio',
      field: 'targetRatio',
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number') return '';
        return `${params.value.toFixed(2)}%`;
      },
      enableRowGroup: true,
    },
    {
      headerName: 'Std Hrs',
      field: 'standardHours',
      enableRowGroup: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Total Hrs',
      field: 'totalHours',
      enableRowGroup: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Bill Rate',
      field: 'billRate',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
    },
    {
      headerName: 'Supervisor',
      valueGetter: (params) =>
        params.data?.firstName == undefined
          ? ''
          : `${params.data?.supervisorFirstName} ${params.data?.supervisorLastName}`,
      enableRowGroup: true,
    },
    {
      headerName: 'Mon',
      field: 'monday',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Tues',
      field: 'tuesday',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Wed',
      field: 'wednesday',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Thur',
      field: 'thursday',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Fri',
      field: 'friday',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Sat',
      field: 'saturday',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
    {
      headerName: 'Sun',
      field: 'sunday',
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'sum',
    },
  ];

  protected readonly weeklySummaryColumnDefs: ColDef<ChargeabilityWeekSummaryGrouped>[] = [
    {
      headerName: 'Employee',
      valueGetter: (params) =>
        params.data?.firstName == undefined
          ? ''
          : `${params.data?.firstName} ${params.data?.lastName}`,
      enableRowGroup: true,
    },
    {
      headerName: 'Target Ratio',
      field: 'targetRatio',
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number') return '';
        return `${params.value.toFixed(2)}%`;
      },
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'avg',
    },
    {
      headerName: 'Current Week',
      field: 'currentWeekRatio',
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number') return '';
        return `${params.value.toFixed(2)}%`;
      },
      cellStyle: (params) => {
        const currentPeriod = params.data?.currentPeriodRatio;
        const target = params.data?.targetRatio;
        if (currentPeriod != null && target != null && currentPeriod < target) {
          return { backgroundColor: '#b91c1c' };
        }
        return undefined;
      },
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'avg',
    },
    {
      headerName: 'Last Week',
      field: 'lastWeekRatio',
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number') return '';
        return `${params.value.toFixed(2)}%`;
      },
      cellStyle: (params) => {
        const currentPeriod = params.data?.currentPeriodRatio;
        const target = params.data?.targetRatio;
        if (currentPeriod != null && target != null && currentPeriod < target) {
          return { backgroundColor: '#b91c1c' };
        }
        return undefined;
      },
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'avg',
    },
    {
      headerName: 'Two Weeks Ago',
      field: 'twoWeeksAgoRatio',
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number') return '';
        return `${params.value.toFixed(2)}%`;
      },
      cellStyle: (params) => {
        const currentPeriod = params.data?.currentPeriodRatio;
        const target = params.data?.targetRatio;
        if (currentPeriod != null && target != null && currentPeriod < target) {
          return { backgroundColor: '#b91c1c' };
        }
        return undefined;
      },
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'avg',
    },
    {
      headerName: 'Current Month',
      field: 'currentPeriodRatio',
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number') return '';
        return `${params.value.toFixed(2)}%`;
      },
      cellStyle: (params) => {
        const currentPeriod = params.data?.currentPeriodRatio;
        const target = params.data?.targetRatio;
        if (currentPeriod != null && target != null && currentPeriod < target) {
          return { backgroundColor: '#b91c1c' };
        }
        return undefined;
      },
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'avg',
    },
    {
      headerName: 'YTD',
      field: 'yearToDateRatio',
      valueFormatter: (params: ValueFormatterParams) => {
        if (typeof params.value !== 'number') return '';
        return `${params.value.toFixed(2)}%`;
      },
      cellStyle: (params) => {
        const ytd = params.data?.yearToDateRatio;
        const target = params.data?.targetRatio;
        if (ytd != null && target != null) {
          if (ytd < target) {
            return { backgroundColor: '#b91c1c' };
          }
          if (ytd >= target) {
            return { backgroundColor: '#16a34a' };
          }
        }
        return undefined;
      },
      enableRowGroup: true,
      enableValue: true,
      aggFunc: 'avg',
    },
  ];

  private loadData(): void {
    const monday = this.getNearestMonday();
    const employeeNumber = this.store.getEmployeeNumber();

    if (employeeNumber && employeeNumber.length === 5) {
      this.loadChargeabilityData(employeeNumber, monday);
    } else {
      this.projectReviewService.getCurrentUserEmployeeNumber().subscribe((empNumber) => {
        this.loadChargeabilityData(empNumber, monday);
      });
    }
  }

  private loadChargeabilityData(employeeNumber: string, monday: Date): void {
    this.chargeabilityService.getChargeabilityReport(monday, employeeNumber).subscribe((data) => {
      this.chargeabilityDailyData.set(data);
    });

    this.chargeabilityService.getChargeabilityWeekSummary(employeeNumber).subscribe((data) => {
      this.chargeabilityWeeklyData.set(data);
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

  private getNearestMonday(): Date {
    const today = new Date();
    const dayOfWeek = today.getDay();
    const daysUntilMonday = (dayOfWeek === 0 ? 6 : 1) - dayOfWeek;
    today.setDate(today.getDate() + daysUntilMonday);
    return today;
  }
}
