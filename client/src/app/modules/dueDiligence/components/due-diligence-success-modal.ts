import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';

@Component({
  selector: 'app-due-diligence-success-modal',
  imports: [Button, Icon, Modal],
  template: `
    <app-modal [(visible)]="visible" title="Queued" width="Small">
      <div class="flex flex-col items-center gap-4 py-4">
        <app-icon iconCode="check_circle" class="text-6xl! text-success" />
        <div class="text-center">
          <div class="font-medium">Request created</div>
          @if (requestId(); as id) {
            <div class="text-sm opacity-70">ID: {{ id }}</div>
          }
        </div>
      </div>
      <ng-template #footer>
        <div class="flex justify-end">
          <app-button text="Close" color="Primary" classes="btn-sm" (click)="visible.set(false)" />
        </div>
      </ng-template>
    </app-modal>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceSuccessModal {
  /** Visibility of the modal */
  readonly visible = model(false);

  /** The ID of the created request */
  readonly requestId = input<number | null>(null);
}
