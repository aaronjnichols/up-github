import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { ClipboardButton } from 'app/components/clipboard-button/clipboard-button';

@Component({
  imports: [ClipboardButton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-clipboard-button
    [text]="'Copy'"
    [textToCopy]="textToCopy()"
    [classes]="classes()" />`,
})
export class ClipboardButtonCellRenderer implements ICellRendererAngularComp {
  protected readonly textToCopy = signal<string>('');
  protected readonly classes = signal<string>('btn-sm');

  agInit(params: ICellRendererParams<unknown, string, unknown>): void {
    this.textToCopy.set(params.value!);
  }

  refresh(): boolean {
    return true;
  }
}
