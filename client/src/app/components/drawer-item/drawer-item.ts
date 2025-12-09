import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon, IconCode } from '../icon/icon';

@Component({
  selector: 'app-drawer-item',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <li>
      @if (openInNewTab()) {
        <a
          [href]="href()"
          target="_blank"
          rel="noopener noreferrer"
          class="flex px-3 py-2 rounded text-lg text-center transition my-1 w-full items-center cursor-pointer text-nowrap"
          [attr.title]="title()"
        >
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          <span class="text-base">{{ text() }}</span>
        </a>
      } @else {
        <button
          type="button"
          class="flex px-3 py-2 rounded text-lg text-center transition my-1 w-full items-center cursor-pointer text-nowrap"
          [attr.title]="title()"
          (click)="selected.emit(routeCode())"
        >
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          <span class="text-base">{{ text() }}</span>
        </button>
      }
    </li>
  `,
})
export class DrawerItem {
  href = input.required<string>();
  text = input.required<string>();
  iconCode = input.required<IconCode>();
  routeCode = input.required<string>();
  openInNewTab = input<boolean>(false);
  title = input('');

  selected = output<string>();
}
