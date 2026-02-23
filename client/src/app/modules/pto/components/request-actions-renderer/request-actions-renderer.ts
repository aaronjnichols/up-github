import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Store } from 'app/modules/pto/services/store';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

@Component({
  selector: 'app-request-actions-renderer',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (!isPinnedRow()) {
      @if (isSupervisor() || isAdmin()) {
        <div class="mt-1 flex flex-row gap-2">
          <button class="btn btn-soft btn-xs btn-success" (click)="approve()">Approve</button>
          <button class="btn btn-soft btn-xs btn-error" (click)="deny()">Deny</button>
          <button class="btn btn-soft btn-xs btn-neutral" (click)="delete()">Delete</button>
        </div>
      } @else {
        <div class="flex">
          <button class="btn-danger btn btn-soft btn-xs" (click)="delete()">Delete</button>
        </div>
      }
    }
  `,
})
export class RequestActionsRenderer implements ICellRendererAngularComp {
  private store = inject(Store);

  requestData = signal<PTORequest | null>(null);
  isPinnedRow = signal<boolean>(false);
  isSupervisor = signal<boolean>(this.store.isSupervisor());
  isAdmin = signal<boolean>(this.store.isAdmin());

  onApprove!: (request: PTORequest) => void;
  onDeny!: (request: PTORequest) => void;
  onDelete!: (request: PTORequest) => void;

  approve() {
    this.onApprove(this.requestData()!);
  }

  deny() {
    this.onDeny(this.requestData()!);
  }

  delete() {
    this.onDelete(this.requestData()!);
  }

  agInit(
    params: ICellRendererParams<PTORequest, PTORequest, PTORequest> & {
      onApprove: (request: PTORequest) => void;
      onDeny: (request: PTORequest) => void;
      onDelete: (request: PTORequest) => void;
    },
  ): void {
    this.isPinnedRow.set(params.node?.rowPinned === 'bottom');
    this.requestData.set(params.data!);
    this.onApprove = params.onApprove;
    this.onDeny = params.onDeny;
    this.onDelete = params.onDelete;
  }

  refresh(params: ICellRendererParams<PTORequest, PTORequest, PTORequest>): boolean {
    this.requestData.set(params.data!);
    return false;
  }
}
