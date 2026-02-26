import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';
import { Avatar } from 'app/components/avatar/avatar';

type AssigneeOption = { id: string; email: string; displayName: string; photoUrl?: string };

@Component({
  selector: 'app-task-assignee-option-renderer',
  imports: [Avatar, CommonModule],
  template: `
    @if (isUnassigned) {
      <span class="text-[10px] font-bold tracking-widest text-base-content/30 uppercase"
        >Unassigned</span
      >
    } @else {
      <span class="flex min-w-0 items-center gap-2">
        <app-avatar
          [photoUrl]="photoUrl"
          [displayName]="displayName"
          [size]="24"
          class="rounded-full"
          [title]="displayName" />
        <span class="truncate text-xs text-base-content/80">{{ displayName }}</span>
      </span>
    }
  `,
  host: {
    class: 'flex h-full w-full items-center',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskAssigneeOptionRenderer implements ICellRendererAngularComp {
  protected isUnassigned = false;
  protected displayName = '';
  protected photoUrl?: string;

  agInit(
    params: ICellRendererParams & {
      assigneeOptions?: AssigneeOption[];
    },
  ): void {
    const value = `${params.value ?? ''}`.trim();
    this.isUnassigned = value === '__unassigned__' || !value;
    if (this.isUnassigned) {
      this.displayName = 'Unassigned';
      this.photoUrl = undefined;
      return;
    }
    const assignee = (params.assigneeOptions ?? []).find(
      (candidate) => candidate.email.toLowerCase() === value.toLowerCase(),
    );
    this.displayName = assignee?.displayName ?? value;
    this.photoUrl = assignee?.photoUrl;
  }

  refresh(
    params: ICellRendererParams & {
      assigneeOptions?: AssigneeOption[];
    },
  ): boolean {
    this.agInit(params);
    return true;
  }
}
