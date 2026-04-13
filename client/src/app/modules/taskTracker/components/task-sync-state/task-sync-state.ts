import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-task-sync-state',
  template: `
    <div class="flex h-full w-full flex-col items-center justify-center gap-4 opacity-40">
      <span class="loading loading-lg loading-spinner text-primary"></span>
      <span class="text-[10px] font-black tracking-[0.2em] uppercase">{{ message() }}</span>
    </div>
  `,
  host: {
    class: 'block h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskSyncState {
  readonly message = input('Synchronizing Data');
}
