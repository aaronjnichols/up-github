import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { Icon, IconCode } from 'app/components/icon/icon';
import { BoardCardField } from '../../viewmodels/board-config';

@Component({
  selector: 'app-board-card-settings',
  imports: [CommonModule, FormsModule, Icon],
  template: `
    <div class="flex flex-col gap-6">
      <div>
        <h3 class="text-sm font-bold tracking-wider text-base-content/60 uppercase">
          Card Configuration
        </h3>
        <p class="mt-1 text-xs text-base-content/40">
          Select which fields should be visible on the board cards.
        </p>
      </div>

      <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
        @for (field of availableFields; track field.key) {
          <label
            class="flex cursor-pointer items-center justify-between rounded-xl border border-base-300 bg-base-100 p-4 transition-all hover:border-primary/30 hover:bg-primary/5"
            [class.border-primary/20]="isFieldVisible(field.key)"
            [class.bg-primary/5]="isFieldVisible(field.key)">
            <div class="flex items-center gap-3">
              <div
                class="flex h-8 w-8 items-center justify-center rounded-lg bg-base-200 text-base-content/60"
                [class.bg-primary/10]="isFieldVisible(field.key)"
                [class.text-primary]="isFieldVisible(field.key)">
                <app-icon [iconCode]="field.icon" class="text-lg" />
              </div>
              <span class="text-sm font-bold text-base-content/70">{{ field.label }}</span>
            </div>

            <input
              type="checkbox"
              class="checkbox checkbox-sm checkbox-primary"
              [checked]="isFieldVisible(field.key)"
              (change)="toggleField(field.key)" />
          </label>
        }
      </div>

      <div class="mt-6 border-t border-base-200 pt-6">
        <h3 class="text-sm font-bold tracking-wider text-base-content/60 uppercase">
          Board Appearance
        </h3>
        <p class="mt-1 text-xs text-base-content/40">General settings for the task board view.</p>

        <div class="mt-4">
          @if (showPersonalSubTasksToggle()) {
            <label
              class="mb-3 flex cursor-pointer items-center justify-between rounded-xl border border-base-300 bg-base-100 p-4 transition-all hover:border-primary/30 hover:bg-primary/5"
              [class.border-primary/20]="personalSubTasksEnabled()"
              [class.bg-primary/5]="personalSubTasksEnabled()">
              <div class="flex items-center gap-3">
                <div
                  class="flex h-8 w-8 items-center justify-center rounded-lg bg-base-200 text-base-content/60"
                  [class.bg-primary/10]="personalSubTasksEnabled()"
                  [class.text-primary]="personalSubTasksEnabled()">
                  <app-icon iconCode="account_tree" class="text-lg" />
                </div>
                <div class="flex flex-col">
                  <span class="text-sm font-bold text-base-content/70">Enable Sub-tasks</span>
                  <span class="text-[10px] font-medium text-base-content/40"
                    >Allow creating sub-tasks for personal tasks</span
                  >
                </div>
              </div>

              <input
                type="checkbox"
                class="checkbox checkbox-sm checkbox-primary"
                [checked]="personalSubTasksEnabled()"
                (change)="personalSubTasksEnabledChanged.emit(!personalSubTasksEnabled())" />
            </label>
          }

          <label
            class="flex cursor-pointer items-center justify-between rounded-xl border border-base-300 bg-base-100 p-4 transition-all hover:border-primary/30 hover:bg-primary/5"
            [class.border-primary/20]="hideSubTasks()"
            [class.bg-primary/5]="hideSubTasks()">
            <div class="flex items-center gap-3">
              <div
                class="flex h-8 w-8 items-center justify-center rounded-lg bg-base-200 text-base-content/60"
                [class.bg-primary/10]="hideSubTasks()"
                [class.text-primary]="hideSubTasks()">
                <app-icon iconCode="view_column" class="text-lg" />
              </div>
              <div class="flex flex-col">
                <span class="text-sm font-bold text-base-content/70">Hide Sub-tasks</span>
                <span class="text-[10px] font-medium text-base-content/40"
                  >Only show top-level tasks as cards on the board</span
                >
              </div>
            </div>

            <input
              type="checkbox"
              class="checkbox checkbox-sm checkbox-primary"
              [checked]="hideSubTasks()"
              (change)="hideSubTasksChanged.emit(!hideSubTasks())" />
          </label>
        </div>
      </div>
    </div>
  `,
  host: {
    class: 'block w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardCardSettings {
  /** Currently visible fields */
  readonly visibleFields = input.required<BoardCardField[]>();

  /** Whether to hide sub-tasks as top-level cards */
  readonly hideSubTasks = input<boolean>(false);

  /** Whether to show personal sub-task toggle */
  readonly showPersonalSubTasksToggle = input<boolean>(false);

  /** Whether sub-tasks are enabled for personal tasks */
  readonly personalSubTasksEnabled = input<boolean>(false);

  /** Emitted when the configuration changes */
  readonly fieldsChanged = output<BoardCardField[]>();

  /** Emitted when sub-task visibility changes */
  readonly hideSubTasksChanged = output<boolean>();

  /** Emitted when personal sub-task setting changes */
  readonly personalSubTasksEnabledChanged = output<boolean>();

  protected readonly availableFields: { key: BoardCardField; label: string; icon: IconCode }[] = [
    { key: 'priority', label: 'Priority', icon: 'signal_cellular_alt' },
    { key: 'dueDate', label: 'Due Date', icon: 'calendar_today' },
    { key: 'assignees', label: 'Assignees', icon: 'group' },
    { key: 'tags', label: 'Tags', icon: 'sell' },
    { key: 'description', label: 'Description', icon: 'notes' },
    { key: 'createdBy', label: 'Created By', icon: 'person' },
    { key: 'createdUtc', label: 'Created Date', icon: 'schedule' },
  ];

  protected isFieldVisible(field: BoardCardField): boolean {
    return this.visibleFields().includes(field);
  }

  protected toggleField(field: BoardCardField): void {
    const current = [...this.visibleFields()];
    const index = current.indexOf(field);

    if (index > -1) {
      current.splice(index, 1);
    } else {
      current.push(field);
    }

    this.fieldsChanged.emit(current);
  }
}
