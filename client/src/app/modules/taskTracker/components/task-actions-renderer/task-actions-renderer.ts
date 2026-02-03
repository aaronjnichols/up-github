import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';
import { Icon } from 'app/components/icon/icon';
import { Task } from '../../viewmodels/task';

type TaskActionsContext = {
  componentParent: {
    onCompleteTask: (task: Task | undefined) => void;
    onUncompleteTask: (task: Task | undefined) => void;
    onEditTask: (task: Task | undefined) => void;
    onDeleteTask: (task: Task | undefined) => void;
  };
};

@Component({
  imports: [CommonModule, Icon],
  template: `
    <div class="flex h-full items-center gap-1">
      @if (params.data?.status === 'Completed') {
        <button
          type="button"
          class="btn btn-circle text-base-content/40 btn-ghost btn-xs hover:text-primary"
          (click)="onUncomplete($event)"
          title="Mark Incomplete">
          <app-icon iconCode="undo" class="text-xs" />
        </button>
      } @else {
        <button
          type="button"
          class="btn btn-circle text-success btn-ghost btn-xs"
          (click)="onComplete($event)"
          title="Mark Complete">
          <app-icon iconCode="check_circle" class="text-xs" />
        </button>
      }
      <button
        type="button"
        class="btn btn-circle text-primary btn-ghost btn-xs"
        (click)="onEdit($event)"
        title="Edit Task">
        <app-icon iconCode="edit" class="text-xs" />
      </button>
      <button
        type="button"
        class="btn btn-circle text-error btn-ghost btn-xs"
        (click)="onDelete($event)"
        title="Delete Task">
        <app-icon iconCode="delete" class="text-xs" />
      </button>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskActionsRenderer implements ICellRendererAngularComp {
  protected params!: ICellRendererParams<Task>;

  agInit(params: ICellRendererParams<Task>): void {
    this.params = params;
  }

  refresh(params: ICellRendererParams<Task>): boolean {
    this.params = params;
    return true;
  }

  protected onComplete(event: MouseEvent) {
    event.stopPropagation();
    (this.params.context as TaskActionsContext).componentParent.onCompleteTask(this.params.data);
  }

  protected onUncomplete(event: MouseEvent) {
    event.stopPropagation();
    (this.params.context as TaskActionsContext).componentParent.onUncompleteTask(this.params.data);
  }

  protected onEdit(event: MouseEvent) {
    event.stopPropagation();
    (this.params.context as TaskActionsContext).componentParent.onEditTask(this.params.data);
  }

  protected onDelete(event: MouseEvent) {
    event.stopPropagation();
    (this.params.context as TaskActionsContext).componentParent.onDeleteTask(this.params.data);
  }
}
