import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'app/components/button/button';
import { ServerViewModel } from 'app/modules/projectFolderCreator/viewmodels/server.view-model';

@Component({
  selector: 'app-server-list',
  imports: [Button],
  template: `
    <div class="flex justify-between items-center mb-4">
      <h2 class="text-xl font-semibold">Servers</h2>
      <app-button [fab]="true" text="Add Server" icon="add" color="Primary" (click)="add.emit()" />
    </div>

    @if (servers().length === 0) {
      <div class="card bg-base-200 border border-base-300">
        <div class="card-body text-center">
          <p class="text-base-content/60">
            No servers found. Create your first server to get started.
          </p>
        </div>
      </div>
    } @else {
      <div class="overflow-x-auto bg-base-100 rounded-lg border border-base-300">
        <table class="table table-zebra">
          <thead class="bg-base-200">
            <tr>
              <th>Name</th>
              <th>Alias</th>
              <th>Base Directory</th>
              <th>Office</th>
              <th class="w-40"></th>
            </tr>
          </thead>
          <tbody>
            @for (server of servers(); track server.id) {
              <tr>
                <td class="font-semibold">{{ server.name }}</td>
                <td class="text-base-content/70">{{ server.alias ?? '' }}</td>
                <td class="text-sm">{{ server.baseDirectory }}</td>
                <td>{{ server.office.name }}</td>
                <td>
                  <div class="flex gap-2">
                    <app-button
                      text="Edit"
                      color="Primary"
                      classes="btn-sm"
                      (click)="edit.emit(server)"
                    />
                    <app-button
                      text="Delete"
                      color="Error"
                      classes="btn-sm btn-soft"
                      (click)="delete.emit(server)"
                    />
                  </div>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServerListComponent {
  /** List of servers to display. */
  readonly servers = input<ServerViewModel[]>([]);

  /** Emitted when user clicks add button. */
  readonly add = output<void>();
  /** Emitted when user clicks edit on a server. */
  readonly edit = output<ServerViewModel>();
  /** Emitted when user clicks delete on a server. */
  readonly delete = output<ServerViewModel>();
}
