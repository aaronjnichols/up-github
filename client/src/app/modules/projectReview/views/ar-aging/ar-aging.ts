import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ArAging } from '../../components/ar-aging/ar-aging';

@Component({
  selector: 'app-ar-aging-view',
  imports: [ArAging],
  template: `<div class="h-full w-full overflow-auto p-2">
    <app-ar-aging />
  </div>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ARAgingView {}
