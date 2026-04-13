import { ScrollingModule } from '@angular/cdk/scrolling';
import { CommonModule, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { Avatar } from 'app/components/avatar/avatar';
import { Icon } from 'app/components/icon/icon';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { TaskService } from '../../services/task-service';
import { Task, TaskHistory } from '../../viewmodels/task';

@Component({
  selector: 'app-task-history-view',
  imports: [Avatar, CommonModule, Icon, ScrollingModule],
  providers: [DatePipe],
  template: `
    <div class="mb-4 text-left">
      <button
        type="button"
        class="flex w-full items-center justify-between rounded-lg border border-base-300/70 bg-base-200/40 px-4 py-2.5 text-left transition-colors hover:bg-base-200/60"
        [class.rounded-b-none]="historyExpanded()"
        (click)="toggleHistory()">
        <div class="flex items-center gap-2">
          <app-icon iconCode="history" class="text-base text-base-content/50" />
          <span class="text-sm font-semibold text-base-content/70">Task History</span>
        </div>
        <div class="flex items-center gap-2">
          @if (isLoadingHistory()) {
            <span class="loading loading-xs loading-spinner text-base-content/30"></span>
          }
          <app-icon
            [iconCode]="historyExpanded() ? 'expand_less' : 'expand_more'"
            class="text-base-content/50" />
        </div>
      </button>

      @if (historyExpanded()) {
        <div
          class="-mt-2 rounded-b-lg border border-t-0 border-base-300/70 bg-base-100/35 px-2 pt-3 pb-2">
          @if (history().length > 0) {
            <div class="relative mb-3 px-2 pt-2">
              <div class="relative">
                <app-icon
                  iconCode="search"
                  class="absolute top-1/2 left-2 -translate-y-1/2 text-[14px]! text-base-content/30" />
                <input
                  type="text"
                  [value]="historyFilter()"
                  (input)="historyFilter.set($any($event.target).value)"
                  placeholder="Filter history..."
                  class="input w-full rounded-lg border-none bg-base-200/50 py-2 pr-4 pl-11! text-xs transition-all focus:bg-base-200 focus:outline-none" />
                @if (historyFilter()) {
                  <button
                    type="button"
                    (click)="historyFilter.set('')"
                    class="absolute top-1/2 right-3 -translate-y-1/2 text-base-content/30 hover:text-base-content">
                    <app-icon iconCode="close" class="text-xs" />
                  </button>
                }
              </div>
            </div>
          }

          @if (history().length === 0 && !isLoadingHistory()) {
            <div class="py-4 text-center text-xs text-base-content/40">No history available.</div>
          } @else if (filteredHistory().length === 0 && historyFilter()) {
            <div class="py-8 text-center text-xs text-base-content/40">
              <div class="mb-2 opacity-50">
                <app-icon iconCode="search_off" class="text-xl" />
              </div>
              No matches found for "{{ historyFilter() }}"
            </div>
          }

          @if (filteredHistory().length > 0) {
            <cdk-virtual-scroll-viewport
              itemSize="62"
              class="custom-scrollbar h-64 w-full overflow-x-hidden">
              <div
                *cdkVirtualFor="let item of filteredHistory(); trackBy: trackHistoryById"
                class="flex gap-3 px-2 py-2.5">
                <div class="mt-1 shrink-0">
                  <app-avatar
                    [photoUrl]="item.changedBy.photoUrl"
                    [displayName]="item.changedBy.displayName"
                    [size]="24"
                    class="bg-primary/10 text-primary" />
                </div>
                <div class="flex-1 space-y-1 overflow-hidden">
                  <div class="flex items-center justify-between gap-2">
                    <span class="truncate text-xs font-bold">{{ item.changedBy.displayName }}</span>
                    <span class="shrink-0 text-[10px] text-base-content/40">{{
                      item.changedAtUtc | date: 'MMM d, h:mm a'
                    }}</span>
                  </div>
                  <p class="text-xs leading-relaxed text-base-content/70">
                    {{ getHistoryMessage(item) }}
                  </p>
                </div>
              </div>
            </cdk-virtual-scroll-viewport>
          }
        </div>
      }
    </div>
  `,
  styles: [
    `
      .custom-scrollbar {
        scrollbar-width: thin;
        scrollbar-color: oklch(var(--bc) / 0.1) transparent;
      }
      .custom-scrollbar::-webkit-scrollbar {
        width: 4px;
      }
      .custom-scrollbar::-webkit-scrollbar-track {
        background: transparent;
      }
      .custom-scrollbar::-webkit-scrollbar-thumb {
        background-color: oklch(var(--bc) / 0.1);
        border-radius: 10px;
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskHistoryView {
  private readonly taskService = inject(TaskService);
  private previousTaskId: number | null = null;

  /** ID of the task to show history for */
  readonly taskId = input.required<number>();
  readonly taskVersion = input<Task | null>(null);

  protected readonly history = signal<TaskHistory[]>([]);
  protected readonly isLoadingHistory = signal(false);
  protected readonly historyExpanded = signal(false);
  protected readonly historyFilter = signal('');

  constructor() {
    effect(() => {
      const taskId = this.taskId();
      this.taskVersion();
      const isExpanded = untracked(() => this.historyExpanded());

      if (this.previousTaskId !== taskId) {
        this.previousTaskId = taskId;
        this.history.set([]);
        this.historyFilter.set('');
        if (isExpanded) {
          this.loadHistory();
        }
        return;
      }

      if (isExpanded) {
        this.loadHistory();
      }
    });
  }

  protected readonly filteredHistory = computed(() => {
    const filter = this.historyFilter().toLowerCase().trim();
    const items = this.history();
    if (!filter) return items;

    return items.filter((item) => {
      const message = this.getHistoryMessage(item).toLowerCase();
      const user = item.changedBy.displayName.toLowerCase();
      const type = item.changeType.toLowerCase();
      const field = (item.field ?? '').toLowerCase();
      const oldVal = (item.oldValue ?? '').toLowerCase();
      const newVal = (item.newValue ?? '').toLowerCase();

      return (
        message.includes(filter) ||
        user.includes(filter) ||
        type.includes(filter) ||
        field.includes(filter) ||
        oldVal.includes(filter) ||
        newVal.includes(filter)
      );
    });
  });

  protected toggleHistory() {
    this.historyExpanded.update((v) => !v);
    if (this.historyExpanded() && this.history().length === 0) {
      this.loadHistory();
    }
  }

  protected loadHistory() {
    this.isLoadingHistory.set(true);
    this.taskService.getTaskHistory(this.taskId()).subscribe({
      next: (h) => {
        this.history.set(h);
        this.isLoadingHistory.set(false);
      },
      error: () => this.isLoadingHistory.set(false),
    });
  }

  protected trackHistoryById(index: number, item: TaskHistory) {
    return item.id;
  }

  protected getHistoryMessage(h: TaskHistory): string {
    switch (h.changeType) {
      case 'Created':
        return this.getCreatedMessage(h);
      case 'Deleted':
        return 'deleted this task';
      case 'Completed':
        return 'marked this task as completed';
      case 'Uncompleted':
        return 'marked this task as incomplete';
      case 'AddAssignee':
        return `added assignee ${h.newValue}`;
      case 'AddAttachment':
        return `added attachment "${h.newValue}"`;
      case 'RemoveAttachment':
        return `removed attachment "${h.oldValue}"`;
      case 'RemoveAssignee':
        return `removed assignee ${h.oldValue}`;
      case 'SetCustomField':
        return this.getSetCustomFieldMessage(h);
      case 'AddTag':
        return `added tag "${h.newValue}"`;
      case 'RemoveTag':
        return `removed tag "${h.oldValue}"`;
      case 'Reordered':
        return this.getReorderedMessage(h);
      case 'SetProperty': {
        const fieldMap: Record<string, string> = {
          Title: 'title',
          Description: 'description',
          DueDate: 'due date',
          Priority: 'priority',
          Status: 'status',
          ProjectId: 'project',
          Requestor: 'requestor',
          ParentTaskId: 'parent task',
        };
        const fieldName = fieldMap[h.field!] || h.field;
        const oldVal = this.getDisplayValue(h.field, h.oldValue);
        const newVal = this.getDisplayValue(h.field, h.newValue);

        if (h.field === 'ParentTaskId') {
          if (!oldVal && newVal) return `converted this task into a sub-task of "${newVal}"`;
          if (oldVal && !newVal) return `removed this task from parent "${oldVal}"`;
          return `moved this task from parent "${oldVal}" to "${newVal}"`;
        }

        if (!oldVal) return `set ${fieldName} to "${newVal}"`;
        if (!newVal) return `cleared ${fieldName} (was "${oldVal}")`;
        return `changed ${fieldName} from "${oldVal}" to "${newVal}"`;
      }
      default:
        return 'modified this task';
    }
  }

  private getCreatedMessage(history: TaskHistory) {
    if (history.field !== 'Source' || !history.newValue) {
      return 'created this task';
    }

    if (history.newValue.startsWith('MailboxImport:')) {
      return `imported this task from mailbox ${history.newValue.replace('MailboxImport:', '')}`;
    }

    if (history.newValue.startsWith('TemplateApply:')) {
      return `created this task from template "${history.newValue.replace('TemplateApply:', '')}"`;
    }

    return 'created this task';
  }

  private getSetCustomFieldMessage(history: TaskHistory) {
    const oldVal = this.getDisplayValue(history.field, history.oldValue);
    const newVal = this.getDisplayValue(history.field, history.newValue);

    if (!oldVal && newVal) return `set custom field ${history.field} to "${newVal}"`;
    if (oldVal && !newVal) return `cleared custom field ${history.field} (was "${oldVal}")`;
    return `changed custom field ${history.field} from "${oldVal}" to "${newVal}"`;
  }

  private getDisplayValue(field: string | undefined, value: string | undefined) {
    if (!value) {
      return null;
    }

    const normalized =
      field === 'Description' ? TiptapUtils.getPlainText(value).trim() : value.trim();
    return normalized.length > 0 ? normalized : null;
  }

  private getReorderedMessage(history: TaskHistory) {
    const oldPosition = this.toDisplayPosition(history.oldValue);
    const newPosition = this.toDisplayPosition(history.newValue);

    if (!oldPosition || !newPosition) {
      return 'reordered this task';
    }

    return `moved this task from position ${oldPosition} to ${newPosition}`;
  }

  private toDisplayPosition(value: string | undefined) {
    if (!value) {
      return null;
    }

    const parsed = Number(value);
    if (Number.isNaN(parsed)) {
      return value;
    }

    return String(parsed + 1);
  }
}
