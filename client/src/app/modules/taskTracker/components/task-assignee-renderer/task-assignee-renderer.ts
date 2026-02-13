import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';

import { Avatar } from 'app/components/user/avatar/avatar';
import { Task } from '../../viewmodels/task';

@Component({
  selector: 'app-task-assignee-renderer',
  imports: [CommonModule, Avatar],
  template: `
    @if (assignees.length > 0) {
      <div class="flex -space-x-2">
        @for (assignee of displayedAssignees; track assignee.user.email) {
          <app-avatar
            [photoUrl]="assignee.user.photoUrl"
            [displayName]="assignee.user.displayName"
            [size]="24"
            class="rounded-full ring-2 ring-base-100 group-[.ag-row-selected]/row:ring-transparent"
            [title]="assignee.user.displayName" />
        }
      </div>
      @if (remainingCount > 0) {
        <span class="ml-2 text-[10px] font-bold text-base-content/40 uppercase">
          +{{ remainingCount }}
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
  private params!: ICellRendererParams<Task>;

  protected assignees: Task['assignees'] = [];
  protected displayedAssignees: Task['assignees'] = [];
  protected remainingCount = 0;

  agInit(params: ICellRendererParams<Task>): void {
    this.params = params;
    this.updateValues();
  }

  refresh(params: ICellRendererParams<Task>): boolean {
    this.params = params;
    this.updateValues();
    return true;
  }

  private updateValues(): void {
    this.assignees = this.params.data?.assignees ?? [];
    this.displayedAssignees = this.assignees.slice(0, 3);
    this.remainingCount = Math.max(0, this.assignees.length - 3);
  }
}
