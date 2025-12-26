import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Button } from '../../components/button/button';
import { ProjectReviewService } from '../services/project-review.service';
import { OutstandingARItem } from '../viewmodels/outstanding-ar';

@Component({
  selector: 'app-outstanding-ar-alerts',
  imports: [Button, CurrencyPipe],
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

  groupedAlerts = computed(() => {
    const alerts = this.projectReviewService.arAlerts.value();

    if (alerts == null) {
      return [];
    }

    const grouped = alerts.reduce(
      (groups, alert) => {
        if (!groups[alert.clientName]) {
          groups[alert.clientName] = [];
        }
        groups[alert.clientName].push(alert);
        return groups;
      },
      {} as Record<string, OutstandingARItem[]>,
    );

    return Object.entries(grouped).map(([clientName, items]) => ({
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
}
