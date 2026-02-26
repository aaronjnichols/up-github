import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';

import { Avatar } from 'app/components/avatar/avatar';
import { Icon } from 'app/components/icon/icon';
import { Task } from '../../viewmodels/task';

@Component({
  selector: 'app-task-assignee-renderer',
  imports: [CommonModule, Avatar, Icon],
  template: `
    @if (assignees().length > 0) {
      <div class="flex items-center -space-x-1">
        @for (assignee of displayedAssignees(); track assignee.user.email) {
          <div class="group/assignee relative flex items-center">
            <app-avatar
              [photoUrl]="assignee.user.photoUrl"
              [displayName]="assignee.user.displayName"
              [size]="24"
              class="rounded-full ring-2 ring-base-100 group-[.ag-row-selected]/row:ring-transparent"
              [title]="assignee.user.displayName" />

            <button
              (click)="onRemove(assignee.user.email, $event)"
              class="absolute -top-1 -right-1 z-10 hidden h-4 w-4 items-center justify-center rounded-full bg-base-100 text-[10px] text-error shadow-sm ring-1 ring-base-300 transition-all group-hover/assignee:flex hover:bg-error hover:text-white"
              title="Remove Assignee">
              <app-icon iconCode="close" class="scale-50" />
            </button>
          </div>
        }
      </div>
      @if (remainingCount() > 0) {
        <span class="ml-2 text-[10px] font-bold text-base-content/40 uppercase">
          +{{ remainingCount() }}
        </span>
      }
    } @else {
      <span class="text-[10px] font-bold tracking-widest text-base-content/30 uppercase"
        >Unassigned</span
      >
    }
  `,
  host: {
    class: 'flex items-center h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskAssigneeRenderer implements ICellRendererAngularComp {
  protected readonly assignees = signal<Task['assignees']>([]);

  protected readonly displayedAssignees = computed(() => this.assignees().slice(0, 3));
  protected readonly remainingCount = computed(() => Math.max(0, this.assignees().length - 3));

  private params!: ICellRendererParams<Task>;

  agInit(params: ICellRendererParams<Task>): void {
    this.params = params;
    this.assignees.set(params.data?.assignees ?? []);
  }

  refresh(params: ICellRendererParams<Task>): boolean {
    this.params = params;
    this.assignees.set(params.data?.assignees ?? []);
    return true;
  }

  protected onRemove(email: string, event: MouseEvent): void {
    event.stopPropagation();

    if (this.params.data?.id) {
      this.params.context.componentParent.removeAssignee(this.params.data.id, email);
    }
  }
}
