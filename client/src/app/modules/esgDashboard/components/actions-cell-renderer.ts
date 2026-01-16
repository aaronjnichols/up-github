import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';
import { Button } from 'app/components/button/button';

export type ActionsCellRendererParams<T> = ICellRendererParams & {
  onEdit?: (data: T) => void;
  onDelete?: (data: T) => void;
};

@Component({
  selector: 'app-esg-actions-cell-renderer',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex gap-1">
      @if (hasEdit()) {
        <app-button
          title="Edit"
          text=""
          icon="edit"
          classes="btn-soft"
          color="Secondary"
          shape="Square"
          size="Small"
          (click)="onEdit()" />
      }
      @if (hasDelete()) {
        <app-button text="Delete" color="Error" size="Small" (click)="onDelete()" />
      }
    </div>
  `,
})
export class EsgActionsCellRenderer<T> implements ICellRendererAngularComp {
  protected readonly hasEdit = signal(false);
  protected readonly hasDelete = signal(false);
  private onEditCallback: ((data: T) => void) | undefined;
  private onDeleteCallback: ((data: T) => void) | undefined;
  private data: T | null = null;

  onEdit(): void {
    if (this.onEditCallback && this.data) {
      this.onEditCallback(this.data);
    }
  }

  onDelete(): void {
    if (this.onDeleteCallback && this.data) {
      this.onDeleteCallback(this.data);
    }
  }

  agInit(params: ActionsCellRendererParams<T>): void {
    this.onEditCallback = params?.onEdit;
    this.onDeleteCallback = params?.onDelete;
    this.data = params.data ?? null;
    this.hasEdit.set(!!this.onEditCallback);
    this.hasDelete.set(!!this.onDeleteCallback);
  }

  refresh(): boolean {
    return false;
  }
}
