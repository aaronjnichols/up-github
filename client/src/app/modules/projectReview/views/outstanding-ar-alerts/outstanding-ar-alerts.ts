import { ChangeDetectionStrategy, Component } from '@angular/core';
import { OutstandingArAlertsComponent } from 'app/modules/projectReview/components/outstanding-ar-alerts/outstanding-ar-alerts';

@Component({
  selector: 'app-outstanding-ar-alerts-view',
  imports: [OutstandingArAlertsComponent],
  template: ` <div class="h-full w-full overflow-auto p-2">
    <app-outstanding-ar-alerts />
  </div>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OutstandingARAlertsView {}
