import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Icon } from 'app/components/icon/icon';

export type SupportMappingActionsCellRendererParams = ICellRendererParams & {
  onEdit: (id: number) => void;
  onDelete: (id: number) => void;
};

@Component({
  selector: 'app-support-mapping-actions-cell-renderer',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex items-center justify-center gap-2">
      <button type="button" class="btn btn-ghost btn-sm" title="Edit mapping" (click)="edit()">
        <app-icon iconCode="edit" />
      </button>
      <button
        type="button"
        class="btn text-error btn-ghost btn-sm"
        title="Delete mapping"
        (click)="remove()">
        <app-icon iconCode="delete" />
      </button>
    </div>
  `,
})
export class SupportMappingActionsCellRenderer implements ICellRendererAngularComp {
  private mappingId: number | null = null;
  private onEditCallback: ((id: number) => void) | undefined;
  private onDeleteCallback: ((id: number) => void) | undefined;

  agInit(params: SupportMappingActionsCellRendererParams): void {
    this.updateState(params);
  }

  refresh(params: SupportMappingActionsCellRendererParams): boolean {
    this.updateState(params);
    return true;
  }

  protected edit(): void {
    if (this.mappingId !== null && this.onEditCallback) {
      this.onEditCallback(this.mappingId);
    }
  }

  protected remove(): void {
    if (this.mappingId !== null && this.onDeleteCallback) {
      this.onDeleteCallback(this.mappingId);
    }
  }

  private updateState(params: SupportMappingActionsCellRendererParams): void {
    this.mappingId = params.data?.id ?? null;
    this.onEditCallback = params.onEdit;
    this.onDeleteCallback = params.onDelete;
  }
}
