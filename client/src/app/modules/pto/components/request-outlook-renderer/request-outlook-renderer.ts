import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ICellRendererAngularComp } from 'ag-grid-angular';
import { ICellRendererParams } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

@Component({
  selector: 'app-request-outlook-renderer',
  imports: [Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (!isPinnedRow()) {
      <div class="mt-1 flex items-center gap-2">
        <app-button
          classes="btn-xs btn-soft"
          (click)="addAttendee(requestData()!)"
          text=""
          title="Add to Outlook"
          icon="calendar_add_on" />
        @if (canDelete()) {
          <app-button
            classes="btn-xs btn-soft"
            color="Error"
            (click)="delete()"
            text=""
            title="Delete Request"
            icon="delete" />
        }
      </div>
    }
  `,
})
export class RequestOutlookRenderer implements ICellRendererAngularComp {
  private requestsService = inject(RequestsService);

  requestData = signal<PTORequest | null>(null);
  isPinnedRow = signal<boolean>(false);
  canDelete = signal<boolean>(false);

  canDeleteRequest!: (request: PTORequest) => boolean;
  onDelete!: (request: PTORequest) => void;

  agInit(
    params: ICellRendererParams<PTORequest, PTORequest, PTORequest> & {
      canDelete: (request: PTORequest) => boolean;
      onDelete: (request: PTORequest) => void;
    },
  ): void {
    this.isPinnedRow.set(params.node?.rowPinned === 'bottom');
    this.requestData.set(params.data!);
    this.canDeleteRequest = params.canDelete;
    this.canDelete.set(this.canDeleteRequest(params.data!));
    this.onDelete = params.onDelete;
  }

  refresh(params: ICellRendererParams<PTORequest, PTORequest, PTORequest>): boolean {
    this.requestData.set(params.data!);
    this.canDelete.set(this.canDeleteRequest(params.data!));
    return false;
  }

  addAttendee(request: PTORequest) {
    this.requestsService.addAttendeeToEvent(request).subscribe();
  }

  delete() {
    if (!this.canDelete()) {
      return;
    }
    this.onDelete(this.requestData()!);
  }
}
