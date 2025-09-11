import { Component, input, output } from '@angular/core';
import { Icon, IconCode } from '../icon/icon';

@Component({
  selector: 'app-drawer-item',
  imports: [Icon],
  template: `
    <li>
      <button
        type="button"
        class="flex px-3 py-2 rounded text-lg text-center hover:bg-gray-700 transition my-1 w-full items-center cursor-pointer text-nowrap"
        routerLinkActive="bg-blue-100 text-blue-700 font-semibold"
        [attr.title]="title()"
        (click)="selected.emit(href())"
      >
        <app-icon [iconCode]="iconCode()" class="w-8 h-8" />
        @if (open()) {
          <span class="text-base ms-3">{{ title() }}</span>
        } @else {
          <span class="text-base">{{ title() }}</span>
        }
      </button>
    </li>
  `,
})
export class DrawerItem {
  href = input.required<string>();
  title = input.required<string>();
  iconCode = input.required<IconCode>();
  open = input<boolean>(false);

  selected = output<string>();
}
