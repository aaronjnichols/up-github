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
          class="flex px-3 py-2 text-lg text-center transition my-1 w-full items-center cursor-pointer text-nowrap border-l-2 border-transparent rounded-none relative hover:border-l-2 hover:border-atwell-red"
          [attr.title]="description()"
        >
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          @if (showText()) {
            <div class="flex flex-col items-start">
              <div class="relative">
                <span class="text-base">{{ text() }}</span>
                @if (isBeta()) {
                  <span
                    class="badge badge-xs badge-primary absolute top-0 right-0 -mr-8 opacity-80"
                  >
                    Beta
                  </span>
                }
              </div>
              <span class="text-xs opacity-80">{{ description() }}</span>
            </div>
          } @else {
            @if (isBeta()) {
              <span
                class="w-2 h-2 rounded-full absolute top-0 right-0 mt-1 mr-2 bg-primary-500"
              ></span>
            }
          }
        </a>
      } @else {
        <button
          type="button"
          class="flex px-3 py-2 text-lg text-center transition my-1 w-full items-center cursor-pointer text-nowrap border-l-2 border-transparent rounded-none relative hover:border-l-2 hover:border-atwell-red"
          [attr.title]="description()"
          (click)="selected.emit(routeCode())"
        >
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          @if (showText()) {
            <div class="flex flex-col items-start">
              <div class="relative">
                <span class="text-base">{{ text() }}</span>
                @if (isBeta()) {
                  <span
                    class="badge badge-xs badge-primary absolute top-0 right-0 bg-primary-500 -mr-8 opacity-80"
                  >
                    Beta
                  </span>
                }
              </div>
              <span class="text-xs opacity-80">{{ description() }}</span>
            </div>
          } @else {
            @if (isBeta()) {
              <span
                class="w-2 h-2 rounded-full absolute top-0 right-0 mt-1 mr-2 bg-primary-500"
              ></span>
            }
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
  isBeta = input<boolean>(false);
  title = input('');

  selected = output<string>();
}
