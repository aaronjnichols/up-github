import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { AutoSaveService } from '../../services/auto-save.service';

@Component({
  selector: 'app-save-indicator',
  imports: [Icon],
  template: `
    <div
      class="flex items-center gap-2 rounded-full border border-base-300/70 bg-base-100/80 px-2.5 py-1 text-xs text-base-content/60">
      @switch (saveStatus()) {
        @case ('saving') {
          <span class="loading loading-xs loading-spinner"></span>
          <span>Saving...</span>
        }
        @case ('saved') {
          <app-icon iconCode="check_circle" class="h-3 w-3 text-[10px] text-success"></app-icon>
          <span>Saved</span>
        }
        @case ('error') {
          <app-icon iconCode="error" class="h-3 w-3 text-[10px] text-error"></app-icon>
          <span>Save failed</span>
        }
        @default {
          <span>All changes saved</span>
        }
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SaveIndicator {
  private readonly autoSaveService = inject(AutoSaveService);
  protected readonly saveStatus = this.autoSaveService.saveStatus;
}
