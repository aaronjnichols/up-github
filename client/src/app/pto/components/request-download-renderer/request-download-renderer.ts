import { Component, inject, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';
import { Icon } from '../../../components/icon/icon';
import { RequestsService } from '../../services/requests-service/requests-service';
import { PTORequest } from '../../viewmodels/pto-request';

@Component({
  selector: 'app-request-download-renderer',
  imports: [Icon],
  template: `
    @if (!isPinnedRow()) {
      <button class="btn btn-sm" (click)="download(requestData()!)">
        <app-icon iconCode="download" class="" />
      </button>
    }
  `,
})
export class RequestDownloadRenderer implements ICellRendererAngularComp {
  private requestsService = inject(RequestsService);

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

  download(request: PTORequest) {
    return this.requestsService.downloadRequest(request);
  }
}
