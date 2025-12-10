import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

@Component({
  selector: 'app-request-outlook-renderer',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (!isPinnedRow()) {
      <div class="mt-1">
        <app-button
          classes="btn-sm btn-secondary bg-base-300 text-neutral"
          (click)="addAttendee(requestData()!)"
          text=""
          icon="calendar_add_on"
        />
      </div>
    }
  `,
})
export class RequestOutlookRenderer implements ICellRendererAngularComp {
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

  addAttendee(request: PTORequest) {
    this.requestsService.addAttendeeToEvent(request).subscribe();
  }
}
