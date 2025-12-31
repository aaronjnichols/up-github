import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

@Component({
  selector: 'app-request-name-renderer',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (!isPinnedRow()) {
      <button class="text-info" (click)="clicked()">
        <u>{{ requestData()?.firstName }} {{ requestData()?.lastName }}</u>
      </button>
    } @else {
      <span class="">{{ requestData()?.firstName }} {{ requestData()?.lastName }}</span>
    }
  `,
})
export class RequestNameRenderer implements ICellRendererAngularComp {
  requestData = signal<PTORequest | null>(null);
  isPinnedRow = signal<boolean>(false);

  onClick!: (request: PTORequest) => void;

  clicked() {
    this.onClick(this.requestData()!);
  }

  agInit(
    params: ICellRendererParams<PTORequest, PTORequest, PTORequest> & {
      onClick: (request: PTORequest) => void;
    },
  ): void {
    this.isPinnedRow.set(params.node?.rowPinned === 'bottom');
    this.requestData.set(params.data!);
    this.onClick = params.onClick;
  }

  refresh(params: ICellRendererParams<PTORequest, PTORequest, PTORequest>): boolean {
    this.requestData.set(params.data!);
    return false;
  }
}
