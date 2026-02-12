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

  /** Emitted when the configuration changes */
  readonly fieldsChanged = output<BoardCardField[]>();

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
