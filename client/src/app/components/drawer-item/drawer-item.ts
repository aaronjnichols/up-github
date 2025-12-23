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
          class="relative my-1 flex w-full cursor-pointer items-center rounded-none border-l-2 border-transparent px-3 py-2 text-center text-lg text-nowrap transition hover:border-l-2 hover:border-atwell-red"
          [attr.title]="description()">
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          @if (showText()) {
            <div class="flex flex-col items-start">
              <div class="relative">
                <span class="text-base">{{ text() }}</span>
                @if (isBeta()) {
                  <span
                    class="absolute top-0 right-0 -mr-8 badge badge-xs opacity-80 badge-primary">
                    Beta
                  </span>
                }
              </div>
              <span class="text-xs opacity-80">{{ description() }}</span>
            </div>
          } @else {
            @if (isBeta()) {
              <span
                class="absolute top-0 right-0 mt-1 mr-2 h-2 w-2 rounded-full bg-primary-500"></span>
            }
          }
        </a>
      } @else {
        <button
          type="button"
          class="relative my-1 flex w-full cursor-pointer items-center rounded-none border-l-2 border-transparent px-3 py-2 text-center text-lg text-nowrap transition hover:border-l-2 hover:border-atwell-red"
          [attr.title]="description()"
          (click)="selected.emit(routeCode())">
          <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
          @if (showText()) {
            <div class="flex flex-col items-start">
              <div class="relative">
                <span class="text-base">{{ text() }}</span>
                @if (isBeta()) {
                  <span
                    class="absolute top-0 right-0 -mr-8 badge bg-primary-500 badge-xs opacity-80 badge-primary">
                    Beta
                  </span>
                }
              </div>
              <span class="text-xs opacity-80">{{ description() }}</span>
            </div>
          } @else {
            @if (isBeta()) {
              <span
                class="absolute top-0 right-0 mt-1 mr-2 h-2 w-2 rounded-full bg-primary-500"></span>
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
