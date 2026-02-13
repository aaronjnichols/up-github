import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { WhiteboardSignalRService } from '../../services/whiteboard-signalr.service';
import { Viewport } from '../../viewmodels/whiteboard-board';

@Component({
  selector: 'app-remote-cursors',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (user of signalRService.remoteUserList(); track user.connectionId) {
      @if (user.cursor) {
        <div
          class="pointer-events-none absolute"
          [style.left.px]="(user.cursor.x - viewport().x) * viewport().zoom"
          [style.top.px]="(user.cursor.y - viewport().y) * viewport().zoom"
          [style.transform]="'scale(' + viewport().zoom + ')'">
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none">
            <path
              d="M5 2L19 12L12 13L9 20L5 2Z"
              fill="currentColor"
              stroke="white"
              stroke-width="1" />
          </svg>
          <span
            class="ml-4 rounded-full border border-primary/30 bg-primary px-2 py-0.5 text-[11px] font-medium whitespace-nowrap text-primary-content shadow-sm">
            {{ user.username }}
          </span>
        </div>
      }
    }
  `,
  styles: `
    :host {
      position: absolute;
      inset: 0;
      overflow: hidden;
      pointer-events: none;
    }
  `,
})
export class RemoteCursorsComponent {
  protected readonly signalRService = inject(WhiteboardSignalRService);

  readonly viewport = input.required<Viewport>();
}
