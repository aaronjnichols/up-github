import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { ColDef } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { ObservatoryActivityLog } from 'app/modules/observatory/models/observatory-activity-log';
import { ObservatoryService } from 'app/modules/observatory/services/observatory-service';

@Component({
  selector: 'app-observatory-index',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Button, NavBar, PageComponent, Table],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar [pageTitle]="'Observatory'" [showFeedback]="false" />
      </ng-template>

      <div class="flex h-full flex-col gap-3">
        <div class="ml-1 flex flex-wrap items-center justify-between gap-3 rounded-box bg-base-200">
          <div class="flex items-center gap-3">
            <span
              class="text-sm font-medium"
              [class.text-base-content]="!showHistorical()"
              [class.text-base-content/50]="showHistorical()">
              Active Users
            </span>
            <input
              type="checkbox"
              class="toggle toggle-primary"
              [checked]="showHistorical()"
              aria-label="Show historical logs"
              (change)="onHistoricalToggleChange($event)" />
            <span
              class="text-sm font-medium"
              [class.text-base-content]="showHistorical()"
              [class.text-base-content/50]="!showHistorical()">
              Historical Logs
            </span>
          </div>

          <app-button
            text="Refresh"
            icon="refresh"
            color="Default"
            [loading]="isLoading()"
            (click)="loadLogs(true)" />
        </div>

        @if (isLoading()) {
          <div class="flex flex-1 items-center justify-center">
            <span class="loading loading-lg loading-ring"></span>
          </div>
        } @else if (errorMessage()) {
          <div class="alert alert-error">
            <span>{{ errorMessage() }}</span>
          </div>
        } @else {
          <app-table [rowData]="logs()" [columnDefs]="columnDefs()" [fullScreen]="true" />
        }
      </div>
    </app-page>
  `,
})
export class ObservatoryIndex implements OnInit {
  private readonly observatoryService = inject(ObservatoryService);

  protected readonly showHistorical = signal(false);
  protected readonly isLoading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly logs = signal<ObservatoryActivityLog[]>([]);
  protected readonly baseColumnDefs: ColDef<ObservatoryActivityLog>[] = [
    { field: 'username', headerName: 'User' },
    { field: 'moduleCode', headerName: 'Module' },
    { field: 'route', headerName: 'Route' },
    {
      field: 'started',
      headerName: 'Started',
      valueFormatter: (params) => this.formatDate(params.value),
    },
    {
      field: 'lastSeen',
      headerName: 'Last Seen',
      valueFormatter: (params) => this.formatDate(params.value),
    },
    {
      field: 'interactionCount',
      headerName: 'Interactions',
    },
  ];
  protected readonly historicalColumnDefs: ColDef<ObservatoryActivityLog>[] = [
    {
      field: 'ended',
      headerName: 'Ended',
      valueFormatter: (params) => this.formatEnded(params.value),
    },
    {
      field: 'endReason',
      headerName: 'End Reason',
      valueFormatter: (params) => this.formatEndReason(params.value),
    },
  ];
  protected readonly columnDefs = computed<ColDef<ObservatoryActivityLog>[]>(() => {
    if (this.showHistorical()) {
      return [...this.baseColumnDefs, ...this.historicalColumnDefs];
    }

    return [...this.baseColumnDefs];
  });

  ngOnInit() {
    this.loadLogs();
  }

  protected onHistoricalChanged(checked: boolean) {
    this.showHistorical.set(checked);
    this.loadLogs();
  }

  protected onHistoricalToggleChange(event: Event) {
    const target = event.target;
    if (!(target instanceof HTMLInputElement)) {
      return;
    }
    this.onHistoricalChanged(target.checked);
  }

  protected loadLogs(forceRefresh = false) {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.observatoryService.getLogs(this.showHistorical(), forceRefresh).subscribe({
      next: (logs) => {
        this.logs.set(logs);
        this.isLoading.set(false);
      },
      error: () => {
        this.logs.set([]);
        this.errorMessage.set('Unable to load observatory activity logs.');
        this.isLoading.set(false);
      },
    });
  }

  private formatDate(value: unknown) {
    if (typeof value !== 'number') {
      return '';
    }

    return new Date(value).toLocaleString();
  }

  private formatEnded(value: unknown) {
    if (typeof value !== 'number') {
      return 'Active';
    }

    return this.formatDate(value);
  }

  private formatEndReason(value: unknown) {
    if (typeof value !== 'string' || value.length === 0) {
      return '-';
    }

    return value;
  }
}
