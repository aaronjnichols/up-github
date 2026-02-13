import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { SignalRService } from 'app/services/signalr/signalr.service';
import { Icon } from '../icon/icon';

@Component({
  selector: 'app-connection-status',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    @if (signalR.isReconnecting()) {
      <div
        class="fixed right-4 bottom-4 z-50 flex items-center gap-2 rounded-lg bg-warning px-4 py-2 text-warning-content shadow-lg">
        <span class="loading loading-sm loading-spinner"></span>
        <span>Reconnecting...</span>
      </div>
    }
    @if (signalR.connectionState() === 'disconnected') {
      <div
        class="fixed right-4 bottom-4 z-50 flex items-center gap-2 rounded-lg bg-error px-4 py-2 text-error-content shadow-lg">
        <app-icon iconCode="cloud_off" />
        <span>Connection lost</span>
        <button class="btn btn-ghost btn-sm" (click)="reconnect()">Retry</button>
      </div>
    }
  `,
})
export class ConnectionStatusComponent {
  protected readonly signalR = inject(SignalRService);

  protected async reconnect(): Promise<void> {
    await this.signalR.connect();
  }
}
