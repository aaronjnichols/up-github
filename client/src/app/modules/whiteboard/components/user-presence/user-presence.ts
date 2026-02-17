import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { WhiteboardSignalRService } from '../../services/whiteboard-signalr.service';

@Component({
  selector: 'app-user-presence',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (signalRService.remoteUserList().length > 0) {
      <div
        class="flex items-center gap-2 rounded-full border border-base-300/70 bg-base-100/80 px-2 py-1">
        <div class="flex -space-x-2">
          @for (user of signalRService.remoteUserList().slice(0, 3); track user.connectionId) {
            <div
              class="flex h-7 w-7 items-center justify-center rounded-full bg-primary text-xs font-semibold text-primary-content ring-2 ring-base-100"
              [title]="user.username">
              {{ getInitials(user.username) }}
            </div>
          }
          @if (signalRService.remoteUserList().length > 3) {
            <div
              class="flex h-7 w-7 items-center justify-center rounded-full bg-neutral text-xs font-semibold text-neutral-content ring-2 ring-base-100">
              +{{ signalRService.remoteUserList().length - 3 }}
            </div>
          }
        </div>
        <span class="text-xs font-medium text-base-content/70">
          {{ signalRService.remoteUserList().length }} online
        </span>
      </div>
    }
  `,
})
export class UserPresenceComponent {
  protected readonly signalRService = inject(WhiteboardSignalRService);

  protected getInitials(username: string): string {
    const parts = username.split('\\').pop()?.split('.') ?? [username];
    return parts
      .map((p) => p[0]?.toUpperCase() ?? '')
      .join('')
      .slice(0, 2);
  }
}
