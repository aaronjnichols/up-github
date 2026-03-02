import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';

@Component({
  selector: 'app-support-error-code-cell-renderer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <code class="rounded bg-base-200 px-2 py-1 font-mono text-sm">{{ value() }}</code> `,
})
export class SupportErrorCodeCellRenderer implements ICellRendererAngularComp {
  protected readonly value = signal('');

  agInit(params: ICellRendererParams<unknown, string>): void {
    this.value.set(params.value ?? '');
  }

  refresh(params: ICellRendererParams<unknown, string>): boolean {
    this.value.set(params.value ?? '');
    return true;
  }
}
