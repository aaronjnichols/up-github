import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-detail-item',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dt class="text-base-content-200">{{ itemTitle() }}</dt>
    <dd class="text-base-content font-semibold">{{ itemValue() }}</dd>
  `,
})
export class DetailItem {
  itemTitle = input<string>('');
  itemValue = input<string | number>('');
}
