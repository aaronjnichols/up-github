import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';
import { Button } from 'app/components/button/button';

export type ReadActionCellRendererParams = ICellRendererParams & {
  onMarkAsRead: (id: number) => void;
};

@Component({
  selector: 'app-read-action-cell-renderer',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (isUnread()) {
      <app-button text="Mark as Read" color="Primary" size="ExtraSmall" (click)="onMarkAsRead()" />
    }
  `,
})
export class ReadActionCellRenderer implements ICellRendererAngularComp {
  protected readonly isUnread = signal(false);
  private onMarkAsReadCallback: ((id: number) => void) | undefined;
  private notificationId: number | null = null;

  agInit(params: ReadActionCellRendererParams): void {
    this.updateState(params);
  }

  refresh(params: ReadActionCellRendererParams): boolean {
    this.updateState(params);
    return true;
  }

  protected onMarkAsRead(): void {
    if (this.onMarkAsReadCallback && this.notificationId !== null) {
      this.onMarkAsReadCallback(this.notificationId);
    }
  }

  private updateState(params: ReadActionCellRendererParams): void {
    this.notificationId = params.data?.id ?? null;
    this.onMarkAsReadCallback = params.onMarkAsRead;
    this.isUnread.set(!params.data?.readTimeUtc);
  }
}
