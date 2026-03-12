import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

export type TaskTrackerTabOption = {
  value: string;
  label: string;
  tone?: 'default' | 'danger';
};

@Component({
  selector: 'app-task-tracker-tabs',
  template: `
    <div class="tabs-box tabs bg-base-300/50">
      @for (tab of tabs(); track tab.value) {
        <button
          type="button"
          [class]="tabClasses(tab)"
          [class.tab-active]="activeTab() === tab.value"
          (click)="activeTabChange.emit(tab.value)">
          {{ tab.label }}
        </button>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskTrackerTabs {
  readonly tabs = input.required<readonly TaskTrackerTabOption[]>();
  readonly activeTab = input.required<string>();

  readonly activeTabChange = output<string>();

  protected tabClasses(tab: TaskTrackerTabOption) {
    const classes = ['tab', 'text-xs', 'font-bold', 'uppercase', 'transition-all'];

    if (tab.tone === 'danger') {
      classes.push('text-error');
    }

    return classes.join(' ');
  }
}
