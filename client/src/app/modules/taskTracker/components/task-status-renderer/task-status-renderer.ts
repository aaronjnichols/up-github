import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';

@Component({
  selector: 'app-task-status-renderer',
  imports: [CommonModule],
  template: `
    <span
      class="badge border-none px-2.5 py-0.5 badge-sm font-semibold tracking-wider uppercase"
      [class]="badgeClass()"
      [style.background-color]="bgColor()"
      [style.color]="textColor()">
      {{ value() }}
    </span>
  `,
  host: {
    class: 'flex items-center h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskStatusRenderer implements ICellRendererAngularComp {
  protected readonly value = signal('');
  protected readonly statusColor = signal<string | undefined>(undefined);

  protected readonly bgColor = computed(() => {
    const color = this.statusColor();
    return color ? color + '20' : '';
  });

  protected readonly textColor = computed(() => this.statusColor() ?? '');

  protected readonly badgeClass = computed(() => {
    if (this.statusColor()) return '';
    switch (this.value()) {
      case 'To Do':
        return 'bg-slate-100 text-slate-600';
      case 'In Progress':
        return 'bg-blue-100 text-blue-600';
      case 'Completed':
        return 'bg-green-100 text-green-600';
      default:
        return 'bg-slate-100 text-slate-600';
    }
  });

  agInit(params: ICellRendererParams & { statusColor?: string }): void {
    this.value.set(params.value);
    this.statusColor.set(params.statusColor);
  }

  refresh(params: ICellRendererParams & { statusColor?: string }): boolean {
    this.agInit(params);
    return true;
  }
}
