import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon, IconCode } from 'app/components/icon/icon';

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
          class="flex px-3 py-2 text-lg text-center transition my-1 w-full items-center cursor-pointer text-nowrap border-l-2 border-transparent rounded-none hover:border-l-2 hover:border-atwell-red"
          [attr.title]="description()"
        >
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          @if (showText()) {
            <div class="flex flex-col items-start">
              <span class="text-base">{{ text() }}</span>
              <span class="text-xs opacity-80">{{ description() }}</span>
            </div>
          }
        </a>
      } @else {
        <button
          type="button"
          class="flex px-3 py-2 text-lg text-center transition my-1 w-full items-center cursor-pointer text-nowrap border-l-2 border-transparent rounded-none hover:border-l-2 hover:border-atwell-red"
          [attr.title]="description()"
          (click)="selected.emit(routeCode())"
        >
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          @if (showText()) {
            <div class="flex flex-col items-start">
              <span class="text-base">{{ text() }}</span>
              <span class="text-xs opacity-80">{{ description() }}</span>
            </div>
          }
        </button>
      }
    </li>
  `,
})
export class DrawerItem {
  href = input.required<string>();
  text = input.required<string>();
  description = input<string>('');
  iconCode = input.required<IconCode>();
  routeCode = input.required<string>();
  openInNewTab = input<boolean>(false);
  showText = input.required<boolean>();
  title = input('');

  selected = output<string>();
}
