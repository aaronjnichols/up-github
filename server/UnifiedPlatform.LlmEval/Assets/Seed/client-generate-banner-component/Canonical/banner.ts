import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';

export type BannerTone = 'info' | 'success' | 'warning' | 'error';

@Component({
  selector: 'app-banner',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="alert flex items-start gap-3"
      [class.alert-info]="tone() === 'info'"
      [class.alert-success]="tone() === 'success'"
      [class.alert-warning]="tone() === 'warning'"
      [class.alert-error]="tone() === 'error'">
      @if (icon()) {
        <app-icon [iconCode]="icon()!" />
      }
      <div class="flex-1">
        <div class="font-semibold">{{ title() }}</div>
        @if (message()) {
          <div>{{ message() }}</div>
        }
      </div>
      <button type="button" class="btn btn-ghost btn-sm" data-testid="dismiss" (click)="dismissed.emit()">
        Dismiss
      </button>
    </div>
  `,
})
export class Banner {
  readonly tone = input<BannerTone>('info');
  readonly title = input<string>('');
  readonly message = input<string>();
  readonly icon = input<IconCode | null>(null);
  readonly dismissed = output<void>();
}
