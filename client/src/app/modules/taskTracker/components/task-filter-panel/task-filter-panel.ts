import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  output,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Avatar } from 'app/components/avatar/avatar';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { TeamMember } from '../../viewmodels/task';

@Component({
  selector: 'app-task-filter-panel',
  imports: [Avatar, Button, CommonModule, FormsModule, Icon],
  template: `
    <div
      class="flex items-center gap-3"
      [class.flex-wrap]="!compact()"
      [class.flex-nowrap]="compact()"
      [class.mb-4]="!compact()"
      [class.justify-between]="!compact()"
      [class.justify-end]="compact()">
      <div
        class="flex min-w-0 items-center gap-2"
        [class.flex-1]="compact()"
        [class.flex-wrap]="!compact()"
        [class.flex-nowrap]="compact()">
        <div
          class="flex items-center gap-2 rounded-full border border-base-300 bg-base-100 px-4 py-1.5 shadow-sm transition-all focus-within:border-primary focus-within:ring-2 focus-within:ring-primary/20"
          [class]="compact() ? 'w-full max-w-72 min-w-0' : 'w-full sm:w-72'">
          <app-icon iconCode="search" class="text-xs text-base-content/60" />
          <input
            #searchInput
            type="text"
            placeholder="Filter Tasks... (/)"
            class="flex-1 border-none bg-transparent text-sm font-bold outline-none placeholder:text-base-content/60"
            [ngModel]="taskFilter()"
            (ngModelChange)="taskFilterChange.emit($event)"
            (keydown.arrowdown)="searchNavigationRequested.emit($any($event))"
            (keydown.enter)="searchNavigationRequested.emit($any($event))" />
          @if (taskFilter()) {
            <button
              class="btn btn-circle text-base-content/30 btn-ghost btn-xs hover:text-error"
              (click)="taskFilterChange.emit('')">
              <app-icon iconCode="close" class="text-[10px]" />
            </button>
          }
        </div>
      </div>

      <div
        class="flex items-center justify-end gap-2"
        [class.flex-wrap]="!compact()"
        [class.flex-nowrap]="compact()"
        [class.shrink-0]="compact()">
        @if (subTasksToggleVisible()) {
          <div
            class="flex items-center gap-2 rounded-full border border-base-300 bg-base-100 px-3 py-1.5 shadow-sm">
            <span class="text-xs font-bold tracking-widest text-base-content/50 uppercase"
              >Show Sub-tasks</span
            >
            <input
              type="checkbox"
              class="toggle toggle-primary toggle-sm"
              [ngModel]="showSubTasks()"
              (ngModelChange)="showSubTasksChange.emit($event)" />
          </div>
        }
        <div
          class="flex items-center gap-2 rounded-full border border-base-300 bg-base-100 px-3 py-1.5 shadow-sm">
          <span class="text-xs font-bold tracking-widest text-base-content/50 uppercase"
            >Hide Completed</span
          >
          <input
            type="checkbox"
            class="toggle toggle-primary toggle-sm"
            [ngModel]="hideCompleted()"
            (ngModelChange)="hideCompletedChange.emit($event)" />
        </div>

        @if (assigneeOptions().length > 0) {
          <div
            class="flex items-center gap-3 rounded-full border border-base-300 bg-base-100 px-3 py-1 shadow-sm">
            <div class="flex -space-x-1">
              @for (member of assigneeOptions(); track member.email) {
                <button
                  (click)="assigneeToggled.emit(member.email)"
                  class="relative flex transition-all hover:z-10 hover:scale-110 active:scale-95"
                  [title]="member.name">
                  <app-avatar
                    [photoUrl]="member.photoUrl"
                    [displayName]="member.name"
                    [size]="30"
                    class="rounded-full ring-2 ring-base-100 transition-all"
                    [class.ring-primary]="selectedAssigneeEmails().has(member.email)"
                    [class.opacity-40]="
                      selectedAssigneeEmails().size > 0 &&
                      !selectedAssigneeEmails().has(member.email)
                    " />
                </button>
              }
            </div>
            @if (selectedAssigneeEmails().size > 0) {
              <app-button
                color="Ghost"
                shape="Circle"
                size="ExtraSmall"
                icon="filter_alt_off"
                text=""
                classes="text-error hover:bg-error/10"
                (click)="assigneeCleared.emit()"
                title="Clear member filter" />
            }
          </div>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskFilterPanel {
  readonly assigneeOptions = input<TeamMember[]>([]);
  readonly compact = input(false);
  readonly hideCompleted = input.required<boolean>();
  readonly selectedAssigneeEmails = input<Set<string>>(new Set());
  readonly showSubTasks = input<boolean>(true);
  readonly subTasksToggleVisible = input<boolean>(false);
  readonly taskFilter = input.required<string>();

  readonly assigneeCleared = output<void>();
  readonly assigneeToggled = output<string>();
  readonly hideCompletedChange = output<boolean>();
  readonly searchNavigationRequested = output<KeyboardEvent>();
  readonly showSubTasksChange = output<boolean>();
  readonly taskFilterChange = output<string>();

  protected readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');

  focusSearchInput() {
    this.searchInput()?.nativeElement.focus();
  }
}
