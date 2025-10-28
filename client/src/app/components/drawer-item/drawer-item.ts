import { Component, input, output } from '@angular/core';
import { Icon, IconCode } from '../icon/icon';

@Component({
  selector: 'app-drawer-item',
  imports: [Icon],
  template: `
    <li>
      <button
        type="button"
        class="flex px-3 py-2 rounded text-lg text-center transition my-1 w-full items-center cursor-pointer text-nowrap"
        [attr.title]="title()"
        (click)="selected.emit(code())"
      >
        <app-icon [iconCode]="iconCode()" class="items-center justify-center" />
        <span class="text-base">{{ text() }}</span>
      </button>
    </li>
  `,
})
export class DrawerItem {
  href = input.required<string>();
  text = input.required<string>();
  iconCode = input.required<IconCode>();
  code = input.required<string>();
  open = input<boolean>(false);
  title = input('');

  selected = output<string>();
}
