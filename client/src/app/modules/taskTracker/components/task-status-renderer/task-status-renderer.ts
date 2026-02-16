import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';

@Component({
  selector: 'app-task-status-renderer',
  imports: [CommonModule],
  template: `
    <span
      class="badge border-none px-2.5 py-0.5 badge-sm font-semibold tracking-wider uppercase"
      [class]="badgeClass">
      {{ value }}
    </span>
  `,
  host: {
    class: 'flex items-center h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskStatusRenderer implements ICellRendererAngularComp {
  protected value = '';
  protected badgeClass = '';

  agInit(params: ICellRendererParams): void {
    this.value = params.value;
    switch (this.value) {
      case 'To Do':
        this.badgeClass = 'bg-slate-100 text-slate-600';
        break;
      case 'In Progress':
        this.badgeClass = 'bg-blue-100 text-blue-600';
        break;
      case 'Completed':
        this.badgeClass = 'bg-green-100 text-green-600';
        break;
      default:
        this.badgeClass = 'bg-slate-100 text-slate-600';
    }
  }

  refresh(params: ICellRendererParams): boolean {
    this.agInit(params);
    return true;
  }
}
