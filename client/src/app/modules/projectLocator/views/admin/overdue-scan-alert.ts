import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { ServerFolderExpandedViewModel } from 'app/modules/projectLocator/services/project-locator.service';

@Component({
  selector: 'app-overdue-scan-alert',
  imports: [CommonModule, Icon, Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (overdueScans().length > 0) {
      <div class="rounded-lg border border-warning p-4">
        <div class="mb-2 flex justify-between">
          <div class="flex items-center gap-2">
            <app-icon iconCode="warning" class="text-warning" />
            <h3>{{ overdueScans().length }} folder(s) overdue for scanning</h3>
          </div>
          <app-button
            icon="close"
            text=""
            classes="btn-ghost btn-sm btn-circle"
            color="Default"
            (click)="onDismiss()" />
        </div>
        <div class="max-h-60 overflow-hidden">
          <div class="max-h-60 overflow-auto">
            <table class="table table-xs whitespace-nowrap">
              <thead>
                <tr>
                  <th>Folder</th>
                  <th>Index</th>
                  <th>Last Scan Started</th>
                  <th>Expected to Start</th>
                  <th>Interval</th>
                  <th>Minutes Overdue</th>
                </tr>
              </thead>
              <tbody>
                @for (folder of sortedOverdueScans(); track folder.id) {
                  <tr class="hover">
                    <td>{{ folder.pathAlias }}</td>
                    <td>{{ folder.indexName }}</td>
                    <td>{{ getLastScanTime(folder) | date: 'short' }}</td>
                    <td>{{ getExpectedScanStartTime(folder) | date: 'short' }}</td>
                    <td>
                      {{ folder.minutesBetweenScans | number }} min ({{
                        folder.minutesBetweenScans / 60 | number
                      }}
                      hr)
                    </td>
                    <td>{{ getMinutesOverdue(folder, currentTime()) | number }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      </div>
    }
  `,
})
export class OverdueScanAlert {
  readonly overdueScans = input<ServerFolderExpandedViewModel[]>([]);
  readonly dismiss = output<void>();

  protected readonly currentTime = signal(Date.now());

  protected readonly sortedOverdueScans = computed(() =>
    [...this.overdueScans()].sort(
      (a, b) =>
        this.getMinutesOverdue(b, this.currentTime()) -
        this.getMinutesOverdue(a, this.currentTime()),
    ),
  );

  protected getLastScanTime(folder: ServerFolderExpandedViewModel): Date | null {
    return folder.lastScanStartedUtc ? new Date(folder.lastScanStartedUtc) : null;
  }

  protected getExpectedScanStartTime(folder: ServerFolderExpandedViewModel): Date | null {
    if (!folder.lastScanStartedUtc) return null;
    const lastScanTime = new Date(folder.lastScanStartedUtc).getTime();
    const expectedStartTime = lastScanTime + folder.minutesBetweenScans * 60 * 1000;
    return new Date(expectedStartTime);
  }

  protected getMinutesOverdue(folder: ServerFolderExpandedViewModel, now: number): number {
    const expectedStartTime = this.getExpectedScanStartTime(folder);
    if (!expectedStartTime) return 0;
    const minutesOverdue = (now - expectedStartTime.getTime()) / (1000 * 60);
    return Math.max(0, Math.round(minutesOverdue));
  }

  protected onDismiss(): void {
    this.dismiss.emit();
  }
}
