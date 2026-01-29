import { ChangeDetectionStrategy, Component } from '@angular/core';
import { EdgeIcon } from '../icon/icons/edge';

@Component({
  selector: 'app-unsupported-browser',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [EdgeIcon],
  template: `
    <div class="-mt-28 flex flex-col items-center gap-4">
      <app-icon-edge class="h-24 w-24"></app-icon-edge>
      <span class="block text-2xl font-semibold">Unsupported Browser</span>
      <span class="block text-lg">
        This application requires Microsoft Edge to run. Please launch Edge and try again.
      </span>
    </div>
  `,
  host: {
    class: 'flex h-full w-full items-center justify-center',
  },
})
export class UnsupportedBrowserView {}
