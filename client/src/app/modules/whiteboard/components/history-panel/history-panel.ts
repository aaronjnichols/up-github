import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { HistoryService } from '../../services/history.service';

@Component({
  selector: 'app-history-panel',
  imports: [DatePipe, Icon],
  host: {
    class:
      'z-20 flex h-full w-64 max-w-full flex-none flex-col overflow-hidden rounded-2xl border border-base-300/70 bg-base-100/90 shadow-xl backdrop-blur',
  },
  template: `
    <div
      class="flex h-12 items-center border-b border-base-300/60 bg-base-200/55 px-4 text-[11px] font-semibold tracking-[0.18em] text-base-content/60 uppercase">
      History
    </div>

    <div class="flex-1 overflow-y-auto">
      <ul class="menu menu-sm p-2" role="listbox" aria-label="History timeline">
        <li class="flex flex-row items-center gap-2 menu-title px-1 py-2">
          <app-icon iconCode="auto_awesome_motion" class="text-xs"></app-icon>
          Timeline
        </li>

        <li role="option" [attr.aria-selected]="undoStack().length === 0">
          <button
            class="flex items-center gap-3 rounded-xl border border-transparent bg-base-100/70 px-2.5 py-2 transition-colors"
            [class.bg-base-100]="undoStack().length === 0"
            [class.border-primary]="undoStack().length === 0"
            (click)="jumpToRoot()">
            <app-icon
              iconCode="fiber_manual_record"
              class="text-[8px] text-base-content/30"></app-icon>
            <div class="flex flex-col">
              <span class="font-medium">Open Board</span>
            </div>
          </button>
        </li>

        @for (action of visualTimeline(); track action.id) {
          <li role="option" [attr.aria-selected]="action.isActive">
            <button
              class="flex items-center gap-3 rounded-xl border border-transparent bg-base-100/70 px-2.5 py-2 transition-colors"
              [class.opacity-50]="action.isFuture"
              [class.bg-base-100]="action.isActive"
              [class.border-primary]="action.isActive"
              (click)="jumpTo(action.id)">
              <app-icon
                [iconCode]="action.isFuture ? 'history' : 'check_circle'"
                class="text-xs"
                [class.text-primary]="action.isActive"
                [class.text-base-content/20]="action.isFuture"></app-icon>

              <div class="flex flex-col overflow-hidden">
                <span
                  class="truncate font-medium transition-all"
                  [class.text-primary]="action.isActive">
                  {{ action.label }}
                </span>
                <span class="text-[10px] opacity-40">{{
                  action.timestamp | date: 'HH:mm:ss'
                }}</span>
              </div>
            </button>
          </li>
        }
      </ul>

      @if (visualTimeline().length === 0) {
        <div class="flex flex-col items-center justify-center p-8 text-center opacity-30">
          <app-icon iconCode="history" class="mb-2 text-3xl"></app-icon>
          <span class="text-xs">No history yet</span>
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HistoryPanel {
  private readonly historyService = inject(HistoryService);

  protected readonly undoStack = this.historyService.undoStack;
  protected readonly redoStack = this.historyService.redoStack;

  protected readonly visualTimeline = computed(() => {
    const undo = this.undoStack().map((a) => ({ ...a, isFuture: false, isActive: false }));
    const redo = [...this.redoStack()]
      .reverse()
      .map((a) => ({ ...a, isFuture: true, isActive: false }));

    // The active action is the last one in the undo stack
    if (undo.length > 0) {
      undo[undo.length - 1].isActive = true;
    }

    return [...undo, ...redo];
  });

  protected jumpTo(id: string): void {
    this.historyService.jumpTo(id);
  }

  protected jumpToRoot(): void {
    const steps = this.undoStack().length;
    for (let i = 0; i < steps; i++) {
      this.historyService.undo();
    }
  }
}
