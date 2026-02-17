import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';

@Component({
  selector: 'app-task-priority-renderer',
  imports: [CommonModule],
  template: `
    <span
      class="badge border-none px-2.5 py-0.5 badge-sm font-semibold tracking-wider uppercase"
      [class]="badgeClass()">
      {{ priorityValue() }}
    </span>
  `,
  host: {
    class: 'flex items-center h-full w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskPriorityRenderer implements ICellRendererAngularComp {
  readonly priority = input<string>();

  private readonly agValue = signal<string | null>(null);

  protected readonly priorityValue = computed(() => this.priority() ?? this.agValue() ?? '');

  protected readonly badgeClass = computed(() => {
    switch (this.priorityValue()) {
      case 'Low':
        return 'bg-slate-100 text-slate-500';
      case 'Medium':
        return 'bg-yellow-100 text-yellow-700';
      case 'High':
        return 'bg-red-100 text-red-600';
      default:
        return 'bg-slate-100 text-slate-500';
    }
  });

  agInit(params: ICellRendererParams): void {
    this.agValue.set(params.value);
  }

  refresh(params: ICellRendererParams): boolean {
    this.agInit(params);
    return true;
  }
}
