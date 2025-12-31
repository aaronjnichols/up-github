import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ColDef, ValueFormatterParams } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { ProjectReviewService } from 'app/modules/projectReview/services/project-review-service';
import { OutstandingARItem } from 'app/modules/projectReview/viewmodels/outstanding-ar';

@Component({
  selector: 'app-outstanding-ar-alerts',
  imports: [Button, CurrencyPipe],
  providers: [CurrencyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div>
    <h2>Outstanding AR Alerts</h2>
    <table class="table table-zebra table-sm">
      <thead>
        <tr>
          <th>Project</th>
          <th>Task</th>
          <th>Invoice</th>
          <th>Project Manager</th>
          <th>Task Manager</th>
          <th>61 - 90</th>
          <th>91 - 120</th>
          <th>120+</th>
        </tr>
      </thead>
      <tbody>
        @for (group of groupedAlerts(); track $index) {
          <tr>
            <td colspan="8">
              <div class="flex items-center gap-2">
                <app-button
                  (click)="toggleClient($index)"
                  type="button"
                  size="ExtraSmall"
                  shape="Square"
                  text=""
                  [icon]="
                    expandedClients()[$index] ? 'keyboard_arrow_down' : 'keyboard_arrow_right'
                  " />
                <span>{{ group.clientName }}</span>
              </div>
            </td>
          </tr>
          @if (expandedClients()[$index]) {
            @for (alert of group.items; track alert.project + alert.task) {
              <tr>
                <td>{{ alert.project }}</td>
                <td>{{ alert.task }}</td>
                <td>{{ alert.invoiceNumber }}</td>
                <td>{{ alert.projectManager }}</td>
                <td>{{ alert.taskManager }}</td>
                <td>{{ alert.ar61To90 | currency }}</td>
                <td>{{ alert.ar91To120 | currency }}</td>
                <td>{{ alert.ar120Plus | currency }}</td>
              </tr>
            }
          }
        }
      </tbody>
    </table>
  </div>`,
})
export class OutstandingArAlertsComponent {
  protected readonly projectReviewService = inject(ProjectReviewService);
  private readonly currencyPipe = inject(CurrencyPipe);

  groupedAlerts = computed(() => {
    const alerts = this.projectReviewService.arAlerts.value();

    if (alerts == null) {
      return [];
    }

    const grouped = new Map<string, OutstandingARItem[]>();
    alerts.forEach((alert) => {
      if (!grouped.has(alert.clientName)) {
        grouped.set(alert.clientName, []);
      }
      grouped.get(alert.clientName)!.push(alert);
    });

    return Array.from(grouped).map(([clientName, items]) => ({
      clientName,
      items,
    }));
  });

  expandedClients = signal<Record<number, boolean>>({});

  toggleClient(index: number) {
    this.expandedClients.update((current) => {
      const newState = { ...current };
      newState[index] = !newState[index];
      return newState;
    });
  }

  protected readonly columnDefs: ColDef<OutstandingARItem>[] = [
    {
      headerName: 'Project',
      field: 'project',
      enableRowGroup: true,
    },
    {
      headerName: 'Task',
      field: 'task',
      enableRowGroup: true,
    },
    {
      headerName: 'Invoice',
      field: 'invoiceNumber',
      enableRowGroup: true,
    },
    {
      headerName: 'Project Manager',
      field: 'projectManager',
      enableRowGroup: true,
    },
    {
      headerName: 'Task Manager',
      field: 'taskManager',
      enableRowGroup: true,
    },
    {
      headerName: '61-90',
      field: 'ar61To90',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
    },
    {
      headerName: '90-120',
      field: 'ar91To120',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
    },
    {
      headerName: '120+',
      field: 'ar120Plus',
      valueFormatter: (params: ValueFormatterParams) => this.formatCurrency(params.value),
      enableRowGroup: true,
      enableValue: true,
    },
  ];

  private formatCurrency(value: number | null | undefined): string {
    if (value == null) {
      return '';
    }
    return this.currencyPipe.transform(value, 'USD', 'symbol', '1.2-2') ?? '';
  }
}
